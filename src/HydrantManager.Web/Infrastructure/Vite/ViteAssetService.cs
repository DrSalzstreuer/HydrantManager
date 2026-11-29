using System.Text.Json;
using System.Text.Json.Serialization;

namespace HydrantManager.Web.Infrastructure.Vite;

public sealed class ViteAssetService(IWebHostEnvironment environment) : IViteAssetService
{
    private readonly Lock _sync = new();
    private Dictionary<string, ManifestEntry>? _manifest;

    public ViteEntryAssets GetEntry(string entryKey)
    {
        var manifest = LoadManifest();
        if (manifest is null || !manifest.TryGetValue(entryKey, out var entry))
        {
            return new ViteEntryAssets(null, [], []);
        }

        var styles = new List<string>();
        var preloads = new List<string>();
        var visited = new HashSet<string>(StringComparer.Ordinal);

        CollectImportedAssets(manifest, entry, styles, preloads, visited);

        var scriptUrl = string.IsNullOrWhiteSpace(entry.File)
            ? null
            : ToDistUrl(entry.File);

        return new ViteEntryAssets(
            scriptUrl,
            styles.Distinct(StringComparer.Ordinal).ToList(),
            preloads.Distinct(StringComparer.Ordinal).ToList());
    }

    private Dictionary<string, ManifestEntry>? LoadManifest()
    {
        if (_manifest is not null && !environment.IsDevelopment())
        {
            return _manifest;
        }

        lock (_sync)
        {
            var manifestPath = Path.Combine(environment.WebRootPath, "dist", ".vite", "manifest.json");
            if (!File.Exists(manifestPath))
            {
                return null;
            }

            var json = File.ReadAllText(manifestPath);
            _manifest = JsonSerializer.Deserialize<Dictionary<string, ManifestEntry>>(json);
            return _manifest;
        }
    }

    private static void CollectImportedAssets(
        Dictionary<string, ManifestEntry> manifest,
        ManifestEntry current,
        List<string> styles,
        List<string> preloads,
        HashSet<string> visited)
    {
        if (current.Css is not null)
        {
            foreach (var css in current.Css)
            {
                styles.Add(ToDistUrl(css));
            }
        }

        if (current.Imports is null)
        {
            return;
        }

        foreach (var importKey in current.Imports)
        {
            if (!visited.Add(importKey) || !manifest.TryGetValue(importKey, out var imported))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(imported.File))
            {
                preloads.Add(ToDistUrl(imported.File));
            }

            CollectImportedAssets(manifest, imported, styles, preloads, visited);
        }
    }

    private static string ToDistUrl(string file) => $"/dist/{file.TrimStart('/')}";

    private sealed class ManifestEntry
    {
        [JsonPropertyName("file")]
        public string File { get; set; } = string.Empty;

        [JsonPropertyName("css")]
        public List<string>? Css { get; set; }

        [JsonPropertyName("imports")]
        public List<string>? Imports { get; set; }
    }
}

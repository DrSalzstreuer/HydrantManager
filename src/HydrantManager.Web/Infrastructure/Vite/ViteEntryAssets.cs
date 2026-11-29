namespace HydrantManager.Web.Infrastructure.Vite;

public sealed record ViteEntryAssets(
    string? ScriptUrl,
    IReadOnlyList<string> StyleUrls,
    IReadOnlyList<string> PreloadChunkUrls);

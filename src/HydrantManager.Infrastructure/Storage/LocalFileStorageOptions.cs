namespace HydrantManager.Infrastructure.Storage;

public sealed class LocalFileStorageOptions
{
    public const string SectionName = "FileStorage";
    public string RootPath { get; set; } = Path.Combine("wwwroot", "uploads");
}

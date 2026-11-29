namespace HydrantManager.Web.Infrastructure.Vite;

public interface IViteAssetService
{
    ViteEntryAssets GetEntry(string entryKey);
}

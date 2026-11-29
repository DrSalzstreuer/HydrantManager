using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace HydrantManager.Web.Infrastructure.Vite;

[HtmlTargetElement("vite-script", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ViteScriptTagHelper(IViteAssetService viteAssetService) : TagHelper
{
    [HtmlAttributeName("entry")]
    public string Entry { get; set; } = string.Empty;

    [HtmlAttributeName("include-styles")]
    public bool IncludeStyles { get; set; } = true;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        if (string.IsNullOrWhiteSpace(Entry))
        {
            return;
        }

        var assets = viteAssetService.GetEntry(Entry);
        var sb = new StringBuilder();

        if (IncludeStyles)
        {
            foreach (var styleUrl in assets.StyleUrls)
            {
                sb.Append("<link rel=\"stylesheet\" href=\"")
                  .Append(HtmlEncoder.Default.Encode(styleUrl))
                  .AppendLine("\" />");
            }
        }

        foreach (var preloadUrl in assets.PreloadChunkUrls)
        {
            sb.Append("<link rel=\"modulepreload\" href=\"")
              .Append(HtmlEncoder.Default.Encode(preloadUrl))
              .AppendLine("\" />");
        }

        if (!string.IsNullOrWhiteSpace(assets.ScriptUrl))
        {
            sb.Append("<script type=\"module\" src=\"")
              .Append(HtmlEncoder.Default.Encode(assets.ScriptUrl))
              .AppendLine("\"></script>");
        }

        output.Content.SetHtmlContent(sb.ToString());
    }
}

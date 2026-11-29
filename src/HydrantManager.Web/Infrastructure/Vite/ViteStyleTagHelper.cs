using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace HydrantManager.Web.Infrastructure.Vite;

[HtmlTargetElement("vite-style", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ViteStyleTagHelper(IViteAssetService viteAssetService) : TagHelper
{
    [HtmlAttributeName("entry")]
    public string Entry { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        if (string.IsNullOrWhiteSpace(Entry))
        {
            return;
        }

        var assets = viteAssetService.GetEntry(Entry);
        if (assets.StyleUrls.Count == 0)
        {
            return;
        }

        var sb = new StringBuilder();
        foreach (var styleUrl in assets.StyleUrls)
        {
            sb.Append("<link rel=\"stylesheet\" href=\"")
              .Append(HtmlEncoder.Default.Encode(styleUrl))
              .AppendLine("\" />");
        }

        output.Content.SetHtmlContent(sb.ToString());
    }
}

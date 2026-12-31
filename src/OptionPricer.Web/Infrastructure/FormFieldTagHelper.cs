using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace OptionPricer.Web.Infrastructure;

[HtmlTargetElement("form-field", Attributes = "for", TagStructure = TagStructure.WithoutEndTag)]
public sealed class FormFieldTagHelper(IHtmlGenerator generator) : TagHelper
{
    [HtmlAttributeName("for")]
    public ModelExpression For { get; set; } = default!;

    [HtmlAttributeName("hint")]
    public string? Hint { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "field");

        output.Content.AppendHtml(generator.GenerateLabel(ViewContext, For.ModelExplorer, For.Name, labelText: null, htmlAttributes: null));
        output.Content.AppendHtml(Input());
        if (Hint is not null)
            output.Content.AppendHtml($"<small class=\"hint\">{System.Net.WebUtility.HtmlEncode(Hint)}</small>");
        output.Content.AppendHtml(generator.GenerateValidationMessage(ViewContext, For.ModelExplorer, For.Name, message: null, tag: "span", htmlAttributes: new { @class = "error" }));
    }

    private IHtmlContent Input()
    {
        var type = Nullable.GetUnderlyingType(For.Metadata.ModelType) ?? For.Metadata.ModelType;
        if (!type.IsEnum)
            return generator.GenerateTextBox(ViewContext, For.ModelExplorer, For.Name, value: For.Model, format: null, htmlAttributes: new { type = "number", step = "any" });

        var current = For.Model?.ToString();
        var items = Enum.GetNames(type).Select(name => new SelectListItem(Humanize(name), name, name == current));
        return generator.GenerateSelect(ViewContext, For.ModelExplorer, optionLabel: null, For.Name, items, allowMultiple: false, htmlAttributes: null);
    }

    private static string Humanize(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + c : c.ToString()));
}

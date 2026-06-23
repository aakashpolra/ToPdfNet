using HtmlAgilityPack;

namespace ToPdfNet.Rendering;

internal sealed class CssStylesheet
{
    private readonly List<CssRule> _rules = [];

    public static CssStylesheet Parse(string? css)
    {
        var stylesheet = new CssStylesheet();
        if (string.IsNullOrWhiteSpace(css))
        {
            return stylesheet;
        }

        var index = 0;
        foreach (var block in css.Split('}', StringSplitOptions.RemoveEmptyEntries))
        {
            var brace = block.IndexOf('{', StringComparison.Ordinal);
            if (brace <= 0)
            {
                continue;
            }

            var selectors = block[..brace].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var declarations = ParseDeclarations(block[(brace + 1)..]);
            foreach (var selector in selectors)
            {
                if (CssSelector.TryCreate(selector, index++, out var parsed))
                {
                    stylesheet._rules.Add(new CssRule(parsed, declarations));
                }
            }
        }

        return stylesheet;
    }

    public RenderStyle Resolve(HtmlNode node, RenderStyle inherited)
    {
        var style = inherited.Clone();
        if (node.NodeType != HtmlNodeType.Element)
        {
            return style;
        }

        style.ApplyElementDefaults(node.Name.ToLowerInvariant());

        foreach (var rule in _rules.OrderBy(item => item.Selector.Specificity).ThenBy(item => item.Selector.SourceOrder))
        {
            if (!rule.Selector.Matches(node))
            {
                continue;
            }

            foreach (var (property, value) in rule.Declarations)
            {
                style.ApplyDeclaration(property, value);
            }
        }

        if (node.GetAttributeValue("style", null) is { } inlineStyle)
        {
            foreach (var (property, value) in ParseDeclarations(inlineStyle))
            {
                style.ApplyDeclaration(property, value);
            }
        }

        return style;
    }

    private static IReadOnlyList<KeyValuePair<string, string>> ParseDeclarations(string text)
    {
        var declarations = new List<KeyValuePair<string, string>>();
        foreach (var declaration in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = declaration.IndexOf(':', StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            declarations.Add(new KeyValuePair<string, string>(
                declaration[..separator].Trim(),
                declaration[(separator + 1)..].Trim()));
        }

        return declarations;
    }

    private sealed record CssRule(CssSelector Selector, IReadOnlyList<KeyValuePair<string, string>> Declarations);
}

internal sealed record CssSelector(string? Tag, string? Class, string? Id, int Specificity, int SourceOrder)
{
    public static bool TryCreate(string selector, int sourceOrder, out CssSelector parsed)
    {
        selector = selector.Trim();
        parsed = new CssSelector(null, null, null, 0, sourceOrder);

        if (selector.Length == 0 || selector.Contains(' ', StringComparison.Ordinal))
        {
            return false;
        }

        string? tag = null;
        string? @class = null;
        string? id = null;

        if (selector.StartsWith(".", StringComparison.Ordinal))
        {
            @class = selector[1..];
        }
        else if (selector.StartsWith("#", StringComparison.Ordinal))
        {
            id = selector[1..];
        }
        else if (selector.Contains(".", StringComparison.Ordinal))
        {
            var parts = selector.Split('.', 2);
            tag = parts[0];
            @class = parts[1];
        }
        else if (selector.Contains("#", StringComparison.Ordinal))
        {
            var parts = selector.Split('#', 2);
            tag = parts[0];
            id = parts[1];
        }
        else
        {
            tag = selector;
        }

        if (string.IsNullOrWhiteSpace(tag) && string.IsNullOrWhiteSpace(@class) && string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        var specificity = (id is null ? 0 : 100) + (@class is null ? 0 : 10) + (tag is null ? 0 : 1);
        parsed = new CssSelector(
            string.IsNullOrWhiteSpace(tag) ? null : tag.ToLowerInvariant(),
            string.IsNullOrWhiteSpace(@class) ? null : @class,
            string.IsNullOrWhiteSpace(id) ? null : id,
            specificity,
            sourceOrder);
        return true;
    }

    public bool Matches(HtmlNode node)
    {
        if (Tag is not null && !node.Name.Equals(Tag, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (Id is not null && !node.GetAttributeValue("id", string.Empty).Equals(Id, StringComparison.Ordinal))
        {
            return false;
        }

        if (Class is not null)
        {
            var classes = node.GetAttributeValue("class", string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!classes.Contains(Class, StringComparer.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}

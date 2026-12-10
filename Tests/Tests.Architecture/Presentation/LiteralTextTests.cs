using System.Xml.Linq;

namespace Erdmier.TagStudioTagEditor.Tests.Architecture.Presentation;

public sealed class LiteralTextTests
{
    private static readonly string[] TextAttributes =
        ["Text", "Content", "Header", "Title", "PlaceholderText", "Watermark", "Tip", "HelpText"];

    private const string AutomationName = "AutomationProperties.Name";

    [ Fact ]
    public void NoViewHoldsLiteralText()
    {
        DirectoryInfo views = new(Path.Combine(PresentationFiles.Directory.FullName, path2: "Views"));

        List<string> offenders = views.EnumerateFiles(searchPattern: "*.axaml", SearchOption.AllDirectories)
                                      .SelectMany(file => FindLiteralText(XDocument.Load(file.FullName))
                                                      .Select(offender => $"{Path.GetRelativePath(views.FullName, file.FullName)}: {offender}"))
                                      .ToList();

        offenders.ShouldBeEmpty("User-facing text belongs in Resources/Strings.resx (SDD §9.7).");
    }

    [ Theory ]
    [ InlineData("<TextBlock Text=\"Hi\" />", 1) ]
    [ InlineData("<Button>Hi</Button>", 1) ]
    [ InlineData("<Button ToolTip.Tip=\"Hi\" />", 1) ]
    [ InlineData("<Button AutomationProperties.Name=\"Hi\" />", 1) ]
    [ InlineData("<Button Content=\"+\" />", 0) ]
    [ InlineData("<TextBlock Text=\"{Binding Name}\" />", 0) ]
    [ InlineData("<TextBlock Name=\"Hi\" />", 0) ]
    [ InlineData("<Window><Design.DataContext><Vm Title=\"Hi\">Hi</Vm></Design.DataContext></Window>", 0) ]
    public void LiteralTextIsFound(string xaml, int expected)
        => FindLiteralText(XDocument.Parse(xaml))
            .Count
            .ShouldBe(expected);

    /// <summary>Finds every piece of user-facing text in <paramref name="document" /> that is not a <c>{…}</c> expression.</summary>
    public static List<string> FindLiteralText(XDocument document)
    {
        List<string> found = [];

        foreach (XElement element in document.Descendants()
                                             .Where(element => !element.AncestorsAndSelf()
                                                                       .Any(ancestor => ancestor.Name.LocalName.StartsWith("Design.", StringComparison.Ordinal))))
        {
            string name = element.Name.LocalName;

            foreach (XText text in element.Nodes()
                                          .OfType<XText>()
                                          .Where(text => IsLiteral(text.Value)))
            {
                found.Add($"{name} = {text.Value.Trim()}");
            }

            foreach (XAttribute attribute in element.Attributes()
                                                    .Where(attribute => !attribute.IsNamespaceDeclaration && IsTextAttribute(attribute.Name.LocalName))
                                                    .Where(attribute => IsLiteral(attribute.Value)))
            {
                found.Add($"{name}.{attribute.Name.LocalName} = {attribute.Value}");
            }
        }

        return found;
    }

    private static bool IsTextAttribute(string attributeName)
    {
        if (attributeName == AutomationName)
        {
            return true;
        }

        string unqualified = attributeName[(attributeName.LastIndexOf(value: '.') + 1)..];

        return unqualified != "Name" && TextAttributes.Contains(unqualified);
    }

    private static bool IsLiteral(string value)
    {
        string trimmed = value.Trim();

        return !trimmed.StartsWith(value: '{') && trimmed.Any(char.IsLetter);
    }
}

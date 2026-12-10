namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Styles;

public sealed class ColoursTests
{
    [ Theory ]
    [ InlineData("CanvasBrush", "#1A1A1E") ]
    [ InlineData("CanvasGridBrush", "#06FFFFFF") ]
    [ InlineData("MenuBarBrush", "#111113") ]
    [ InlineData("ToolbarBrush", "#1F1F23") ]
    [ InlineData("SidebarBrush", "#1F1F23") ]
    [ InlineData("ChromeBorderBrush", "#2A2A2E") ]
    [ InlineData("ControlFillBrush", "#28282E") ]
    [ InlineData("ControlBorderBrush", "#3A3A40") ]
    [ InlineData("ControlTextBrush", "#B0B0B8") ]
    [ InlineData("ActiveLayoutFillBrush", "#3A5A80") ]
    [ InlineData("ActiveLayoutBorderBrush", "#4A7AB0") ]
    [ InlineData("ActiveLayoutTextBrush", "#C0D8F0") ]
    [ InlineData("TextPrimaryBrush", "#D4D4D8") ]
    [ InlineData("TextSecondaryBrush", "#8B8B92") ]
    [ InlineData("TextMutedBrush", "#6B6B72") ]
    [ InlineData("TagFillBrush", "#2C2C32") ]
    [ InlineData("TagBorderBrush", "#55555E") ]
    [ InlineData("TagHoverBorderBrush", "#9A9AA6") ]
    [ InlineData("TagLabelBrush", "#E4E4E8") ]
    [ InlineData("TagSelectedBorderBrush", "#FFFFFF") ]
    [ InlineData("TagSelectedGlowBrush", "#388CAADC") ]
    [ InlineData("TagCategoryMarkerBrush", "#99FFFFFF") ]
    [ InlineData("SearchMatchBorderBrush", "#6B9FD4") ]
    [ InlineData("SearchChildBorderBrush", "#4F7099") ]
    [ InlineData("LensAccentBrush", "#D4B26A") ]
    [ InlineData("PrimaryButtonFillBrush", "#2D6B3F") ]
    [ InlineData("PrimaryButtonBorderBrush", "#3A8A50") ]
    [ InlineData("PrimaryButtonTextBrush", "#C0E8C8") ]
    [ InlineData("DestructiveButtonFillBrush", "#6A2020") ]
    [ InlineData("DestructiveButtonBorderBrush", "#8A3030") ]
    [ InlineData("DestructiveButtonTextBrush", "#F0A0A0") ]
    [ InlineData("ToastSuccessFillBrush", "#1A3A2A") ]
    [ InlineData("ToastSuccessBorderBrush", "#2A6A3A") ]
    [ InlineData("ToastSuccessTextBrush", "#A0F0B0") ]
    [ InlineData("ToastWarningFillBrush", "#4A3A1A") ]
    [ InlineData("ToastWarningBorderBrush", "#7A6020") ]
    [ InlineData("ToastWarningTextBrush", "#F0D080") ]
    [ InlineData("ToastErrorFillBrush", "#4A1A1A") ]
    [ InlineData("ToastErrorBorderBrush", "#7A2020") ]
    [ InlineData("ToastErrorTextBrush", "#F0A0A0") ]
    [ InlineData("LinkSelectedBrush", "#E682B4FF") ]
    [ InlineData("LinkHoveredBrush", "#CCB4B4D2") ]
    [ InlineData("LinkSearchHighlightedBrush", "#6682AAE6") ]
    [ InlineData("LinkSearchOtherBrush", "#0AA0A0B4") ]
    [ InlineData("LinkDimmedBrush", "#08A0A0B4") ]
    [ InlineData("LinkRestingBrush", "#14A0A0B4") ]
    [ InlineData("LensLinkOnPathBrush", "#B3D4B26A") ]
    [ InlineData("LensLinkOffPathBrush", "#33D4B26A") ]
    [ InlineData("LensLinkOtherBrush", "#08A0A0B4") ]
    public Task EveryColourIsDefined(string key, string colour)
        => HeadlessSession.RunAsync(() =>
        {
            Avalonia.Application.Current!.TryGetResource(key, null, out object? resource).ShouldBeTrue();

            SolidColorBrush brush = resource.ShouldBeOfType<SolidColorBrush>();

            brush.Color.ShouldBe(Color.Parse(colour));
        });
}
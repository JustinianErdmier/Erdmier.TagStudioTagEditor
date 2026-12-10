namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>One button of a prompt.</summary>
/// <param name="Label">The words on the button; an <c>_</c> marks its access key.</param>
/// <param name="Kind">How the button looks.</param>
/// <param name="IsDefault">Whether <c>Enter</c> presses the button.</param>
/// <param name="IsCancel">Whether <c>Esc</c> presses the button.</param>
/// <param name="IsEnabled">Whether the button can be pressed.</param>
public sealed record DialogButton(string Label, DialogButtonKind Kind, bool IsDefault = false, bool IsCancel = false, bool IsEnabled = true);

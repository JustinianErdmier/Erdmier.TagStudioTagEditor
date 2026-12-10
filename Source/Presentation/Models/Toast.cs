namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>One message on show in the toast stack. Toasts are compared by reference, so two with the same words are still two.</summary>
/// <param name="kind">What the toast reports.</param>
/// <param name="message">The words to show.</param>
public sealed class Toast(ToastKind kind, string message)
{
    /// <summary>Gets what the toast reports.</summary>
    public ToastKind Kind { get; } = kind;

    /// <summary>Gets the words to show.</summary>
    public string Message { get; } = message;
}

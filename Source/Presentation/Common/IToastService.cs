namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Shows short messages that clear themselves (SDD §7.8).</summary>
public interface IToastService
{
    /// <summary>Shows a toast for three seconds, or until it is clicked.</summary>
    /// <param name="kind">What the toast reports.</param>
    /// <param name="message">The words to show.</param>
    void Show(ToastKind kind, string message);
}

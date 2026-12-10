namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>What a toast reports, which decides its colours (SDD §10.1).</summary>
public enum ToastKind
{
    /// <summary>Something worked.</summary>
    Success,

    /// <summary>Something worked, but not as the user might expect.</summary>
    Warning,

    /// <summary>Something failed.</summary>
    Error
}

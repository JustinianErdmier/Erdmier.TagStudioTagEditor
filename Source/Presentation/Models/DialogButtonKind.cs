namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>How a prompt's button looks.</summary>
public enum DialogButtonKind
{
    /// <summary>The ordinary grey button.</summary>
    Plain,

    /// <summary>The green button for the answer the prompt hopes for.</summary>
    Primary,

    /// <summary>The red button for the answer that loses something.</summary>
    Destructive
}

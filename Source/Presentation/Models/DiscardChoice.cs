namespace Erdmier.TagStudioTagEditor.Presentation.Models;

/// <summary>What the user answered when asked about unsaved changes.</summary>
public enum DiscardChoice
{
    /// <summary>Keep the document open and change nothing. Also the answer when the prompt is closed any other way.</summary>
    Cancel,

    /// <summary>Save the changes, then go on.</summary>
    Save,

    /// <summary>Throw the changes away and go on.</summary>
    Discard
}

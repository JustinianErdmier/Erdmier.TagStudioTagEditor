using Microsoft.Extensions.Logging.Abstractions;

namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Makes the document the XAML designer's view models hang on: it has nothing to open or save, so none of its commands may run.</summary>
internal static class DesignDocument
{
    /// <summary>Makes a document and the canvas's view model it shows its graph on.</summary>
    /// <param name="toasts">The toast stack, where the caller shows one; otherwise the document has its own.</param>
    /// <returns>The pair.</returns>
    public static (DocumentService Documents, GraphViewModel View) Create(ToastHostViewModel? toasts = null)
    {
        GraphViewModel view = new();

        return (new DocumentService(null!, null!, toasts ?? new ToastHostViewModel(), view, NullLogger<DocumentService>.Instance), view);
    }
}

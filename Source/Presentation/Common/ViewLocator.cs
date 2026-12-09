using Avalonia.Controls.Templates;

namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Maps each <c>*ViewModel</c> to the <c>*View</c> at the parallel path under <c>Views/</c> by name (SDD §9.6).</summary>
public sealed class ViewLocator : IDataTemplate
{
    /// <inheritdoc />
    public Control? Build(object? param)
    {
        if (param is null)
        {
            return null;
        }

        string viewModelTypeName = param.GetType()
                                        .FullName
                                   ?? string.Empty;

        string viewTypeName = viewModelTypeName.Replace(oldValue: ".ViewModels.", newValue: ".Views.", StringComparison.Ordinal)
                                               .Replace(oldValue: "ViewModel", newValue: "View", StringComparison.Ordinal);

        Type? viewType = Type.GetType(viewTypeName);

        if (viewType is null)
        {
            return new TextBlock
            {
                Text = $"View not found: {viewTypeName}"
            };
        }

        return (Control)Activator.CreateInstance(viewType)!;
    }

    /// <inheritdoc />
    public bool Match(object? data) => data is ViewModelBase;
}

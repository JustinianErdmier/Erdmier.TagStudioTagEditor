using Avalonia.Platform.Storage;

using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Shows the discard prompt as a modal window over the main window, and the file pickers through its storage provider.</summary>
/// <param name="owner">Gets the window the dialogues belong to; called each time, as the window may not exist when the service is made.</param>
/// <param name="store">The graph store, which says how its files are filtered and named.</param>
public sealed class DialogService(Func<Window> owner, IGraphStore store) : IDialogService
{
    /// <inheritdoc />
    public async Task<DiscardChoice> AskToDiscardAsync(bool canSave)
    {
        DialogButton save = new(Strings.DiscardSave, DialogButtonKind.Primary, IsDefault: true, IsEnabled: canSave);
        DialogButton discard = new(Strings.DiscardDiscard, DialogButtonKind.Destructive);
        DialogButton cancel = new(Strings.Cancel, DialogButtonKind.Plain, IsCancel: true);

        ConfirmDialogViewModel viewModel = new(Strings.DiscardHeading, detail: null, [ save, discard, cancel ]);

        Window dialog = new()
        {
            Title = Strings.AppTitle,
            Width = 340,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            CanMinimize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = (IBrush) Avalonia.Application.Current!.FindResource("SidebarBrush")!,
            Content = viewModel
        };

        viewModel.CloseRequested += (_, _) => dialog.Close();

        await dialog.ShowDialog(owner());

        if (ReferenceEquals(viewModel.Chosen, save))
        {
            return DiscardChoice.Save;
        }

        return ReferenceEquals(viewModel.Chosen, discard) ? DiscardChoice.Discard : DiscardChoice.Cancel;
    }

    /// <inheritdoc />
    public async Task<GraphLocation?> PickFileToOpenAsync()
    {
        IReadOnlyList<IStorageFile> files = await owner().StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            FileTypeFilter = [ FileType() ]
        });

        return ToLocation(files.Count > 0 ? files[0] : null);
    }

    /// <inheritdoc />
    public async Task<GraphLocation?> PickFileToSaveAsync(string? currentFileName)
    {
        GraphStoreDescription description = store.Describe();

        IStorageFile? file = await owner().StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = currentFileName ?? description.DefaultFileName,
            DefaultExtension = Path.GetExtension(description.FilePattern).TrimStart('.'),
            FileTypeChoices = [ FileType() ],
            ShowOverwritePrompt = true
        });

        return ToLocation(file);
    }

    private FilePickerFileType FileType() => new(Strings.GraphFileType) { Patterns = [ store.Describe().FilePattern ] };

    // A file with no local path cannot be a graph location, so it counts as cancelled.
    private static GraphLocation? ToLocation(IStorageFile? file) => file?.TryGetLocalPath() is { } path ? new GraphLocation(path) : null;
}

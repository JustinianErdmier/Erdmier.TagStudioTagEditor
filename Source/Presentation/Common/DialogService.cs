using Avalonia.Platform.Storage;

using Erdmier.TagStudioTagEditor.Application.Common.Abstractions;

namespace Erdmier.TagStudioTagEditor.Presentation.Common;

/// <summary>Shows the prompts and the tag editor as modal windows over the main window, and the file pickers through its storage provider.</summary>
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

        await ShowPromptAsync(viewModel);

        if (ReferenceEquals(viewModel.Chosen, save))
        {
            return DiscardChoice.Save;
        }

        return ReferenceEquals(viewModel.Chosen, discard) ? DiscardChoice.Discard : DiscardChoice.Cancel;
    }

    /// <inheritdoc />
    public async Task<TagDraft?> EditTagAsync(TagGraph graph, int? tagId, int? parentId = null)
    {
        TagEditorViewModel viewModel = new(graph, tagId, parentId);
        Window over = owner();
        Window dialog = MakeDialog(viewModel, viewModel.Title, width: 400);

        // As tall as the form, up to a limit; past it the form scrolls and its buttons stay in view.
        dialog.MaxHeight = over.ClientSize.Height * 0.85;
        viewModel.CloseRequested += (_, _) => dialog.Close();
        dialog.Opened += (_, _) => KeepBottomWithin(dialog, over);

        await dialog.ShowDialog(over);

        return viewModel.Draft;
    }

    /// <inheritdoc />
    public async Task<bool> ConfirmDeleteAsync(string displayName)
    {
        DialogButton cancel = new(Strings.Cancel, DialogButtonKind.Plain, IsCancel: true);
        DialogButton delete = new(Strings.DeleteConfirm, DialogButtonKind.Destructive);

        ConfirmDialogViewModel viewModel = new(string.Format(CultureInfo.CurrentCulture, Strings.DeleteHeading, displayName), Strings.DeleteDetail, [ cancel, delete ]);

        await ShowPromptAsync(viewModel);

        return ReferenceEquals(viewModel.Chosen, delete);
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

    // The dialogue opens centred and grows downwards, so each time its height changes it moves up by whatever would take its bottom past its owner's, or the screen's working area if that
    // ends higher. It never goes above its owner's top. Positions are in physical pixels and sizes in units.
    private static void KeepBottomWithin(Window dialog, Window owner)
    {
        // The title bar and borders, which the client size leaves out.
        double frame = dialog.FrameSize is { } size ? size.Height - dialog.ClientSize.Height : 0;

        dialog.SizeChanged += (_, change) =>
        {
            double bottom = owner.Position.Y + (owner.FrameSize ?? owner.ClientSize).Height * owner.DesktopScaling;

            if (dialog.Screens.ScreenFromWindow(owner) is { } screen)
            {
                bottom = Math.Min(bottom, screen.WorkingArea.Bottom);
            }

            double past = dialog.Position.Y + (change.NewSize.Height + frame) * dialog.DesktopScaling - bottom;
            int    top = Math.Max(owner.Position.Y, dialog.Position.Y - (int) Math.Ceiling(past));

            if (past > 0 && top < dialog.Position.Y)
            {
                dialog.Position = dialog.Position.WithY(top);
            }
        };
    }

    private Task ShowPromptAsync(ConfirmDialogViewModel viewModel)
    {
        Window dialog = MakeDialog(viewModel, Strings.AppTitle, width: 340);

        viewModel.CloseRequested += (_, _) => dialog.Close();

        return dialog.ShowDialog(owner());
    }

    private static Window MakeDialog(ViewModelBase content, string title, double width)
        => new()
        {
            Title = title,
            Width = width,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            CanMinimize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = (IBrush) Avalonia.Application.Current!.FindResource("SidebarBrush")!,
            Content = content
        };

    private FilePickerFileType FileType() => new(Strings.GraphFileType) { Patterns = [ store.Describe().FilePattern ] };

    // A file with no local path cannot be a graph location, so it counts as cancelled.
    private static GraphLocation? ToLocation(IStorageFile? file) => file?.TryGetLocalPath() is { } path ? new GraphLocation(path) : null;
}

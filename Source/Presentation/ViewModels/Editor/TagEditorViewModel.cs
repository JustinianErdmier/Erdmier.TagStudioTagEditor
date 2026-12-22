namespace Erdmier.TagStudioTagEditor.Presentation.ViewModels.Editor;

/// <summary>The form for one tag (SDD §7.6). It works on a copy: the graph is not touched, and <see cref="Draft" /> holds the values once saved.</summary>
public sealed partial class TagEditorViewModel : ViewModelBase
{
    private const int MostMatches = 8;

    private readonly TagGraph _graph;
    private readonly Tag? _tag;
    private readonly string _openedAliasText;
    private readonly List<int> _parentIds;
    private readonly List<int> _exclusionIds;
    private int? _disambiguationId;
    private bool _excludesItself;

    /// <summary>Initialises the view model for the XAML designer.</summary>
    public TagEditorViewModel() : this(TagGraph.Empty, tagId: null, parentId: null)
    {
    }

    /// <summary>Opens the form for a tag of a graph, or for a new one.</summary>
    /// <param name="graph">The graph.</param>
    /// <param name="tagId">The ID of the tag to edit, or <see langword="null" /> for a new tag.</param>
    /// <param name="parentId">The parent a new tag starts with, or <see langword="null" /> for none. Ignored for an existing tag.</param>
    public TagEditorViewModel(TagGraph graph, int? tagId, int? parentId)
    {
        _graph = graph;
        _tag = tagId is { } id ? graph.ById[id] : null;
        _parentIds = _tag is not null ? graph.ParentsOf[_tag.Id].ToList() : parentId is { } parent ? [ parent ] : [];
        _exclusionIds = _tag?.ExclusionIds.ToList() ?? [];
        _disambiguationId = _tag?.DisambiguationId;
        _openedAliasText = string.Join(", ", _tag?.Aliases ?? []);

        Name = _tag?.Name ?? "";
        Shorthand = _tag?.Shorthand ?? "";
        AliasText = _openedAliasText;
        IsCategory = _tag?.IsCategory ?? false;
        IsHidden = _tag?.IsHidden ?? false;
        ParentSearch = "";
    }

    /// <summary>Gets the dialogue's title.</summary>
    public string Title => _tag is null ? Strings.CreateTag : Strings.EditTag;

    /// <summary>Gets the save button's label.</summary>
    public string SaveLabel => _tag is null ? Strings.CreateTag : Strings.SaveChanges;

    /// <summary>Gets or sets the name.</summary>
    [ ObservableProperty ]
    [ NotifyPropertyChangedFor(nameof(Categories), nameof(Preview)) ]
    [ NotifyCanExecuteChangedFor(nameof(SaveCommand)) ]
    public partial string Name { get; set; }

    /// <summary>Gets or sets the shorthand.</summary>
    [ ObservableProperty ]
    public partial string Shorthand { get; set; }

    /// <summary>Gets or sets the aliases, separated by commas.</summary>
    [ ObservableProperty ]
    public partial string AliasText { get; set; }

    /// <summary>Gets or sets whether the tag is a category.</summary>
    [ ObservableProperty ]
    [ NotifyPropertyChangedFor(nameof(Categories)) ]
    public partial bool IsCategory { get; set; }

    /// <summary>Gets or sets whether the tag is hidden.</summary>
    [ ObservableProperty ]
    public partial bool IsHidden { get; set; }

    /// <summary>Gets or sets the text looked for among the tags that could be added as a parent.</summary>
    [ ObservableProperty ]
    [ NotifyPropertyChangedFor(nameof(IsSearching), nameof(ParentMatches), nameof(HasNoMatches)) ]
    public partial string ParentSearch { get; set; }

    /// <summary>Gets the chosen parents, in order.</summary>
    public IReadOnlyList<EditedParent> Parents => _parentIds.Select(Parent).ToArray();

    /// <summary>Gets whether there is anything to search for.</summary>
    public bool IsSearching => !string.IsNullOrWhiteSpace(ParentSearch);

    /// <summary>Gets the first eight tags the search offers as parents; empty while <see cref="ParentSearch" /> is blank.</summary>
    public IReadOnlyList<EditedParent> ParentMatches
    {
        get
        {
            if (!IsSearching)
            {
                return [];
            }

            string text = ParentSearch.Trim();

            return _graph.Tags.Where(tag => tag.Id != _tag?.Id && !_parentIds.Contains(tag.Id) && IsMatch(tag, text))
                         .Take(MostMatches)
                         .Select(tag => Parent(tag.Id))
                         .ToArray();
        }
    }

    /// <summary>Gets whether a search has found nothing.</summary>
    public bool HasNoMatches => IsSearching && ParentMatches.Count == 0;

    /// <summary>Gets the category rows: this tag when it is a category, then every category among the parents and their ancestors, by name.</summary>
    public IReadOnlyList<EditedCategory> Categories
    {
        get
        {
            IEnumerable<EditedCategory> inherited = TagHierarchy.WithAncestors(_graph, _parentIds)
                                                                .Where(id => id != _tag?.Id)
                                                                .Select(id => _graph.ById[id])
                                                                .Where(category => category.IsCategory)
                                                                .OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
                                                                .ThenBy(category => category.Id)
                                                                .Select(category => new EditedCategory(category.Id, _graph.DisplayName(category), !_exclusionIds.Contains(category.Id)));

            return IsCategory ? [ ThisTag(), .. inherited ] : inherited.ToArray();
        }
    }

    /// <summary>Gets the display name the tag would have, or <see langword="null" /> when no parent disambiguates it.</summary>
    public string? Preview
        => _disambiguationId is null
               ? null
               : _graph.DisplayName(new Tag { Id = _tag?.Id ?? 0, Name = Name.Trim(), DisambiguationId = _disambiguationId });

    /// <summary>Gets the saved values, or <see langword="null" /> until the form is saved.</summary>
    public TagDraft? Draft { get; private set; }

    /// <summary>Raised when the form has been saved or cancelled and should close.</summary>
    public event EventHandler? CloseRequested;

    private EditedParent Parent(int id)
    {
        Tag tag = _graph.ById[id];

        string label = tag.Shorthand.Length > 0 ? string.Format(CultureInfo.CurrentCulture, Strings.NameWithShorthand, tag.Name, tag.Shorthand) : tag.Name;

        return new EditedParent(id, label, _disambiguationId == id);
    }

    // The row for the tag itself has no ID, as a new tag has none yet.
    private EditedCategory ThisTag()
    {
        string name = Name.Trim();
        string label = name.Length > 0 ? string.Format(CultureInfo.CurrentCulture, Strings.ThisTag, name) : Strings.ThisTagUnnamed;
        bool   isShown = _tag is null ? !_excludesItself : !_exclusionIds.Contains(_tag.Id);

        return new EditedCategory(Id: null, label, isShown);
    }

    private static bool IsMatch(Tag tag, string text)
        => tag.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
           || tag.Shorthand.Contains(text, StringComparison.OrdinalIgnoreCase)
           || tag.Aliases.Any(alias => alias.Contains(text, StringComparison.OrdinalIgnoreCase));

    private void ParentsChanged()
    {
        OnPropertyChanged(nameof(Parents));
        OnPropertyChanged(nameof(ParentMatches));
        OnPropertyChanged(nameof(HasNoMatches));
        OnPropertyChanged(nameof(Categories));
        OnPropertyChanged(nameof(Preview));
    }

    [ RelayCommand ]
    private void AddParent(int id)
    {
        _parentIds.Add(id);
        ParentSearch = "";

        ParentsChanged();
    }

    [ RelayCommand ]
    private void AddFirstMatch()
    {
        if (ParentMatches is [ EditedParent first, .. ])
        {
            AddParent(first.Id);
        }
    }

    [ RelayCommand ]
    private void RemoveParent(int id)
    {
        _parentIds.Remove(id);

        if (_disambiguationId == id)
        {
            _disambiguationId = null;
        }

        ParentsChanged();
    }

    [ RelayCommand ]
    private void ToggleDisambiguation(int id)
    {
        _disambiguationId = _disambiguationId == id ? null : id;

        ParentsChanged();
    }

    [ RelayCommand ]
    private void ToggleCategory(EditedCategory category)
    {
        if ((category.Id ?? _tag?.Id) is { } id)
        {
            // Only this entry changes: exclusions for categories no longer inherited are kept (R-7).
            if (!_exclusionIds.Remove(id))
            {
                _exclusionIds.Add(id);
            }
        }
        else
        {
            _excludesItself = !_excludesItself;
        }

        OnPropertyChanged(nameof(Categories));
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    [ RelayCommand(CanExecute = nameof(CanSave)) ]
    private void Save()
    {
        Draft = new TagDraft
        {
            Name = Name.Trim(),
            Shorthand = Shorthand.Trim(),
            // Text left alone keeps the tag's own list, as an alias read from a file may hold a comma.
            Aliases = AliasText == _openedAliasText ? _tag?.Aliases ?? [] : AliasText.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
            IsCategory = IsCategory,
            IsHidden = IsHidden,
            DisambiguationId = _disambiguationId,
            ExclusionIds = _exclusionIds.ToArray(),
            ParentIds = _parentIds.ToArray(),
            ExcludesItself = _excludesItself
        };

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [ RelayCommand ]
    private void Cancel() => CloseRequested?.Invoke(this, EventArgs.Empty);
}

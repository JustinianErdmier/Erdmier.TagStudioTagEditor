namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.ViewModels.Editor;

public sealed class TagEditorViewModelTests
{
    private static Tag Named(int id, string name, bool category = false) => new() { Id = id, Name = name, IsCategory = category };

    // A tag with something in every field: two parents, one disambiguating, and exclusions that include itself and a tag that no longer exists.
    private static TagGraph Full()
        => TagGraph.From(
            [
                new Tag { Id = 1000, Name = "Vehicles", Shorthand = "Veh", IsCategory = true },
                Named(1001, "Toys"),
                new Tag
                {
                    Id = 1002,
                    Name = "Car",
                    Shorthand = "Au",
                    Aliases = [ "Motor", "Foo, Bar" ],
                    IsCategory = true,
                    IsHidden = true,
                    DisambiguationId = 1000,
                    ExclusionIds = [ 5555, 1002, 1000 ]
                }
            ],
            [ new TagLink(1002, 1000), new TagLink(1002, 1001) ]);

    private static IEnumerable<string> Labels(IEnumerable<EditedCategory> categories) => categories.Select(category => category.Label);

    private static EditedCategory Row(TagEditorViewModel viewModel, int? id) => viewModel.Categories.Single(category => category.Id == id);

    private static TagDraft Save(TagEditorViewModel viewModel)
    {
        viewModel.SaveCommand.Execute(null);

        return viewModel.Draft.ShouldNotBeNull();
    }

    [ Fact ]
    public void AnExistingTagFillsTheFields()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: 1002, parentId: null);

        viewModel.Title.ShouldBe(Strings.EditTag);
        viewModel.SaveLabel.ShouldBe(Strings.SaveChanges);
        viewModel.Name.ShouldBe("Car");
        viewModel.Shorthand.ShouldBe("Au");
        viewModel.AliasText.ShouldBe("Motor, Foo, Bar");
        viewModel.IsCategory.ShouldBeTrue();
        viewModel.IsHidden.ShouldBeTrue();
        viewModel.ParentSearch.ShouldBeEmpty();
        viewModel.Parents.ShouldBe([ new EditedParent(1000, "Vehicles (Veh)", IsDisambiguating: true), new EditedParent(1001, "Toys", IsDisambiguating: false) ]);
        viewModel.Categories.ShouldBe([ new EditedCategory(Id: null, "Car (this tag)", IsShown: false), new EditedCategory(1000, "Vehicles", IsShown: false) ]);
        viewModel.Preview.ShouldBe("Car (Veh)");
        viewModel.Draft.ShouldBeNull();
    }

    [ Fact ]
    public void ANewTagStartsBlank()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: null, parentId: null);

        viewModel.Title.ShouldBe(Strings.CreateTag);
        viewModel.SaveLabel.ShouldBe(Strings.CreateTag);
        viewModel.Name.ShouldBeEmpty();
        viewModel.Shorthand.ShouldBeEmpty();
        viewModel.AliasText.ShouldBeEmpty();
        viewModel.IsCategory.ShouldBeFalse();
        viewModel.IsHidden.ShouldBeFalse();
        viewModel.Parents.ShouldBeEmpty();
        viewModel.Categories.ShouldBeEmpty();
        viewModel.Preview.ShouldBeNull();
    }

    [ Fact ]
    public void ANewChildStartsWithItsParent()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: null, parentId: 1000);
        viewModel.Name = "Lorry";

        viewModel.Parents.ShouldBe([ new EditedParent(1000, "Vehicles (Veh)", IsDisambiguating: false) ]);
        Save(viewModel).ParentIds.ShouldBe([ 1000 ]);
    }

    [ Fact ]
    public void SavingUnchangedKeepsEveryField()
    {
        TagGraph graph = Full();
        TagEditorViewModel viewModel = new(graph, tagId: 1002, parentId: null);

        TagGraph saved = graph.Update(1002, Save(viewModel)).Value.Graph;

        Tag before = graph.ById[1002];
        Tag after = saved.ById[1002];

        after.Name.ShouldBe(before.Name);
        after.Shorthand.ShouldBe(before.Shorthand);
        after.Aliases.ShouldBe(before.Aliases);
        after.IsCategory.ShouldBe(before.IsCategory);
        after.IsHidden.ShouldBe(before.IsHidden);
        after.DisambiguationId.ShouldBe(before.DisambiguationId);
        after.ExclusionIds.ShouldBe(before.ExclusionIds);
        saved.ParentsOf[1002].ShouldBe(graph.ParentsOf[1002]);
    }

    [ Fact ]
    public void UntouchedAliasesAreKeptAsTheyWere()
    {
        TagEditorViewModel renamed = new(Full(), tagId: 1002, parentId: null);
        renamed.Name = "Automobile";

        Save(renamed).Aliases.ShouldBe([ "Motor", "Foo, Bar" ]);

        TagEditorViewModel touched = new(Full(), tagId: 1002, parentId: null);
        touched.AliasText += ", Wagon";

        Save(touched).Aliases.ShouldBe([ "Motor", "Foo", "Bar", "Wagon" ]);
    }

    [ Fact ]
    public void AliasesAreSplitAndTrimmed()
    {
        TagEditorViewModel viewModel = new(TagGraph.Empty, tagId: null, parentId: null);
        viewModel.Name = "Tag";
        viewModel.AliasText = " a, ,b ";

        Save(viewModel).Aliases.ShouldBe([ "a", "b" ]);
    }

    [ Fact ]
    public void ABlankNameCannotBeSaved()
    {
        TagEditorViewModel viewModel = new(TagGraph.Empty, tagId: null, parentId: null);
        int changes = 0;
        viewModel.SaveCommand.CanExecuteChanged += (_, _) => changes++;

        viewModel.SaveCommand.CanExecute(null).ShouldBeFalse();

        viewModel.Name = "   ";

        viewModel.SaveCommand.CanExecute(null).ShouldBeFalse();

        viewModel.Name = " Tag ";

        viewModel.SaveCommand.CanExecute(null).ShouldBeTrue();
        changes.ShouldBeGreaterThan(0);

        bool closed = false;
        viewModel.CloseRequested += (_, _) => closed = true;

        Save(viewModel).Name.ShouldBe("Tag");
        closed.ShouldBeTrue();
    }

    [ Fact ]
    public void CancellingGivesNoDraft()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: 1002, parentId: null);
        bool closed = false;
        viewModel.CloseRequested += (_, _) => closed = true;

        viewModel.CancelCommand.Execute(null);

        closed.ShouldBeTrue();
        viewModel.Draft.ShouldBeNull();
    }

    [ Fact ]
    public void ThePickerOffersTheRightTags()
    {
        // The tag being edited, its parent, ten others whose names match, one matching by shorthand and one by alias.
        List<Tag> tags =
        [
            Named(1000, "Match self"),
            Named(1001, "Match parent"),
            new Tag { Id = 1002, Name = "Shorty", Shorthand = "XyZ" },
            new Tag { Id = 1003, Name = "Other", Aliases = [ "Quux" ] }
        ];
        tags.AddRange(Enumerable.Range(2000, 10).Select(id => Named(id, $"Match {id}")));

        TagEditorViewModel viewModel = new(TagGraph.From(tags, [ new TagLink(1000, 1001) ]), tagId: 1000, parentId: null);

        viewModel.ParentMatches.ShouldBeEmpty();
        viewModel.HasNoMatches.ShouldBeFalse();

        viewModel.ParentSearch = "   ";

        viewModel.ParentMatches.ShouldBeEmpty();
        viewModel.HasNoMatches.ShouldBeFalse();

        viewModel.ParentSearch = " MATCH ";

        viewModel.ParentMatches.Select(match => match.Id).ShouldBe(Enumerable.Range(2000, 8));

        viewModel.ParentSearch = "xyz";

        viewModel.ParentMatches.ShouldBe([ new EditedParent(1002, "Shorty (XyZ)", IsDisambiguating: false) ]);

        viewModel.ParentSearch = "quu";

        viewModel.ParentMatches.Select(match => match.Id).ShouldBe([ 1003 ]);

        viewModel.ParentSearch = "nothing like it";

        viewModel.ParentMatches.ShouldBeEmpty();
        viewModel.HasNoMatches.ShouldBeTrue();

        viewModel.AddFirstMatchCommand.Execute(null);

        viewModel.Parents.Count.ShouldBe(1);
        viewModel.ParentSearch.ShouldBe("nothing like it");

        viewModel.ParentSearch = "match 2003";
        viewModel.AddFirstMatchCommand.Execute(null);

        viewModel.Parents.Select(parent => parent.Id).ShouldBe([ 1001, 2003 ]);
        viewModel.ParentSearch.ShouldBeEmpty();

        viewModel.ParentSearch = "match 2003";

        viewModel.ParentMatches.ShouldBeEmpty();
    }

    [ Fact ]
    public void ASecondDisambiguatingParentReplacesTheFirst()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: 1002, parentId: null);

        viewModel.ToggleDisambiguationCommand.Execute(1001);

        viewModel.Parents.Select(parent => parent.IsDisambiguating).ShouldBe([ false, true ]);
        Save(viewModel).DisambiguationId.ShouldBe(1001);
    }

    [ Fact ]
    public void ClickingTheChosenOneClearsIt()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: 1002, parentId: null);

        viewModel.ToggleDisambiguationCommand.Execute(1000);

        viewModel.Parents.ShouldAllBe(parent => !parent.IsDisambiguating);
        viewModel.Preview.ShouldBeNull();
        Save(viewModel).DisambiguationId.ShouldBeNull();
    }

    [ Fact ]
    public void RemovingItClearsIt()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: 1002, parentId: null);

        viewModel.RemoveParentCommand.Execute(1000);

        viewModel.Preview.ShouldBeNull();

        // Adding it back does not bring the choice back.
        viewModel.AddParentCommand.Execute(1000);

        viewModel.Parents.ShouldAllBe(parent => !parent.IsDisambiguating);
        Save(viewModel).DisambiguationId.ShouldBeNull();
    }

    [ Fact ]
    public void ThePreviewFollows()
    {
        TagGraph graph = Full();
        TagEditorViewModel viewModel = new(graph, tagId: 1002, parentId: null);
        List<string?> raised = [];
        viewModel.PropertyChanged += (_, change) => raised.Add(change.PropertyName);

        viewModel.Name = " Van ";

        raised.ShouldContain(nameof(TagEditorViewModel.Preview));
        viewModel.Preview.ShouldBe("Van (Veh)");

        viewModel.ToggleDisambiguationCommand.Execute(1001);

        viewModel.Preview.ShouldBe("Van (Toys)");

        TagGraph saved = graph.Update(1002, Save(viewModel)).Value.Graph;

        saved.DisplayName(saved.ById[1002]).ShouldBe(viewModel.Preview);
    }

    // Leaf's parent is Mid, Mid's is "beta" and "beta"'s is "Zed": the categories are two and three levels up.
    private static TagGraph Levels()
        => TagGraph.From(
            [ Named(1000, "Zed", category: true), Named(1001, "beta", category: true), Named(1002, "Mid"), Named(1003, "Alpha", category: true), Named(1004, "Leaf") ],
            [ new TagLink(1002, 1001), new TagLink(1001, 1000) ]);

    [ Fact ]
    public void TheCategoriesFollowTheParents()
    {
        TagEditorViewModel viewModel = new(Levels(), tagId: 1004, parentId: null);
        viewModel.Categories.ShouldBeEmpty();

        viewModel.AddParentCommand.Execute(1002);

        Labels(viewModel.Categories).ShouldBe([ "beta", "Zed" ]);

        viewModel.AddParentCommand.Execute(1003);

        Labels(viewModel.Categories).ShouldBe([ "Alpha", "beta", "Zed" ]);

        // This tag's row comes first, whatever its name.
        viewModel.IsCategory = true;

        Labels(viewModel.Categories).ShouldBe([ "Leaf (this tag)", "Alpha", "beta", "Zed" ]);

        viewModel.Name = "Twig";

        viewModel.Categories[0].Label.ShouldBe("Twig (this tag)");

        viewModel.Name = " ";

        viewModel.Categories[0].Label.ShouldBe(Strings.ThisTagUnnamed);

        viewModel.IsCategory = false;
        viewModel.RemoveParentCommand.Execute(1002);

        Labels(viewModel.Categories).ShouldBe([ "Alpha" ]);
    }

    [ Fact ]
    public void TogglingACategoryExcludesIt()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: 1002, parentId: null);

        // Its own row and Vehicles start hidden.
        viewModel.ToggleCategoryCommand.Execute(Row(viewModel, id: null));

        Row(viewModel, id: null).IsShown.ShouldBeTrue();
        Save(viewModel).ExclusionIds.ShouldBe([ 5555, 1000 ]);

        viewModel.ToggleCategoryCommand.Execute(Row(viewModel, 1000));

        Row(viewModel, 1000).IsShown.ShouldBeTrue();
        Save(viewModel).ExclusionIds.ShouldBe([ 5555 ]);

        viewModel.ToggleCategoryCommand.Execute(Row(viewModel, 1000));
        viewModel.ToggleCategoryCommand.Execute(Row(viewModel, id: null));

        TagDraft draft = Save(viewModel);
        draft.ExclusionIds.ShouldBe([ 5555, 1000, 1002 ]);
        draft.ExcludesItself.ShouldBeFalse();
    }

    [ Fact ]
    public void ANewTagCanHideItself()
    {
        TagEditorViewModel viewModel = new(Full(), tagId: null, parentId: null);
        viewModel.Name = "Boats";
        viewModel.IsCategory = true;

        Row(viewModel, id: null).IsShown.ShouldBeTrue();

        viewModel.ToggleCategoryCommand.Execute(Row(viewModel, id: null));

        Row(viewModel, id: null).IsShown.ShouldBeFalse();

        TagDraft draft = Save(viewModel);
        draft.ExcludesItself.ShouldBeTrue();
        draft.ExclusionIds.ShouldBeEmpty();

        viewModel.ToggleCategoryCommand.Execute(Row(viewModel, id: null));

        Save(viewModel).ExcludesItself.ShouldBeFalse();
    }

    [ Fact ]
    public void ALoopOfParentsOpens()
    {
        TagGraph graph = TagGraph.From(
            [ Named(1000, "A", category: true), Named(1001, "B", category: true) ],
            [ new TagLink(1000, 1001), new TagLink(1001, 1000) ]);

        TagEditorViewModel viewModel = new(graph, tagId: 1000, parentId: null);

        viewModel.Parents.Select(parent => parent.Label).ShouldBe([ "B" ]);
        Labels(viewModel.Categories).ShouldBe([ "A (this tag)", "B" ]);
    }
}

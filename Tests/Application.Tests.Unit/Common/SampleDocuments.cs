namespace Erdmier.TagStudioTagEditor.Application.Tests.Unit.Common;

/// <summary>Documents whose tag and link counts differ, so that a swapped count shows in a log entry.</summary>
public static class SampleDocuments
{
    /// <summary>A graph of three tags and one link.</summary>
    public static GraphDocument ThreeTagsOneLink { get; } =
        new(TagGraph.From([new Tag { Id = 1000, Name = "A" }, new Tag { Id = 1001, Name = "B" }, new Tag { Id = 1002, Name = "C" }], [new TagLink(ChildId: 1001, ParentId: 1000)]),
            Layout: null);
}

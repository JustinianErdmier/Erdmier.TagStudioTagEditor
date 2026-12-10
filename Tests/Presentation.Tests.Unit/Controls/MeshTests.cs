using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class MeshTests
{
    private static readonly Rect Everywhere = new(-100000, -100000, 200000, 200000);

    [ Fact ]
    public void TheLastHolderToLetGoFreesIt()
    {
        MeshBuilder builder = new(1, Everywhere);

        builder.AddTriangle(new Point2(0, 0), new Point2(10, 0), new Point2(0, 10), new ImmutableSolidColorBrush(Colors.White));

        Mesh       mesh = builder.Build();
        SKVertices part = mesh.Parts.ShouldHaveSingleItem().Vertices;

        mesh.Share();
        mesh.Release();

        part.Handle.ShouldNotBe(IntPtr.Zero);

        mesh.Release();

        part.Handle.ShouldBe(IntPtr.Zero);
    }

    // An index past 65,536 corners would not fit its 16 bits, and the builder throws rather than let it wrap.
    [ Theory ]
    [ InlineData(8000, 2) ]
    [ InlineData(2, 60000) ]
    public void AMeshTooLargeForItsIndicesIsSplit(int lines, int points)
    {
        MeshBuilder  builder = new(1, Everywhere);
        ImmutablePen pen = new(new ImmutableSolidColorBrush(Colors.White));

        for (int line = 0; line < lines; line++)
        {
            builder.AddLine([ ..Enumerable.Range(0, points).Select(i => new Point2(i, line)) ], pen);
        }

        Mesh mesh = builder.Build();

        mesh.Parts.Count.ShouldBeGreaterThan(1);
        mesh.Release();
    }

    [ Fact ]
    public void ALineOutOfReachIsLeftOut()
    {
        MeshBuilder  builder = new(1, new Rect(0, 0, 100, 100));
        ImmutablePen pen = new(new ImmutableSolidColorBrush(Colors.White));

        builder.AddLine([ new Point2(0, 200), new Point2(100, 200) ], pen);

        builder.Build().Parts.ShouldBeEmpty();
    }

    [ Fact ]
    public void ALineOfNoLengthIsLeftOut()
    {
        MeshBuilder builder = new(1, Everywhere);

        builder.AddLine([ new Point2(5, 5), new Point2(5, 5) ], new ImmutablePen(new ImmutableSolidColorBrush(Colors.White)));

        builder.Build().Parts.ShouldBeEmpty();
    }
}

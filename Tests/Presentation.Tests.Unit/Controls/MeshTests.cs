using SkiaSharp;

namespace Erdmier.TagStudioTagEditor.Presentation.Tests.Unit.Controls;

public sealed class MeshTests
{
    [ Fact ]
    public void TheLastHolderToLetGoFreesIt()
    {
        MeshBuilder builder = new(1);

        builder.AddTriangle(new Point2(0, 0), new Point2(10, 0), new Point2(0, 10), new ImmutableSolidColorBrush(Colors.White));

        Mesh       mesh = builder.Build();
        SKVertices part = mesh.Parts.ShouldHaveSingleItem();

        mesh.Share();
        mesh.Release();

        part.Handle.ShouldNotBe(IntPtr.Zero);

        mesh.Release();

        part.Handle.ShouldBe(IntPtr.Zero);
    }

    [ Fact ]
    public void AMeshTooLargeForItsIndicesIsSplit()
    {
        MeshBuilder  builder = new(1);
        ImmutablePen pen = new(new ImmutableSolidColorBrush(Colors.White));

        for (int i = 0; i < 1000; i++)
        {
            builder.AddLine([ new Point2(0, i), new Point2(100, i) ], pen);
        }

        Mesh mesh = builder.Build();

        mesh.Parts.Count.ShouldBeGreaterThan(1);
        mesh.Release();
    }

    [ Fact ]
    public void ALineOfNoLengthIsLeftOut()
    {
        MeshBuilder builder = new(1);

        builder.AddLine([ new Point2(5, 5), new Point2(5, 5) ], new ImmutablePen(new ImmutableSolidColorBrush(Colors.White)));

        builder.Build().Parts.ShouldBeEmpty();
    }
}

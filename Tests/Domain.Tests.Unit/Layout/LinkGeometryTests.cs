namespace Erdmier.TagStudioTagEditor.Domain.Tests.Unit.Layout;

public sealed class LinkGeometryTests
{
    [ Fact ]
    public void TheCurveBendsLeftOfTheWayItGoes()
    {
        Point2 forwards = LinkGeometry.ControlPoint(new Point2(0, 0), new Point2(100, 0));
        Point2 backwards = LinkGeometry.ControlPoint(new Point2(100, 0), new Point2(0, 0));

        forwards.X.ShouldBe(50, 0.001);
        forwards.Y.ShouldBe(15, 0.001);
        backwards.X.ShouldBe(50, 0.001);
        backwards.Y.ShouldBe(-15, 0.001);
    }

    [ Fact ]
    public void TheBendStopsAtSixtyPixels()
    {
        Point2 control = LinkGeometry.ControlPoint(new Point2(0, 0), new Point2(1000, 0));

        control.X.ShouldBe(500, 0.001);
        control.Y.ShouldBe(60, 0.001);
    }

    [ Fact ]
    public void ALinkOfNoLengthDoesNotBend()
    {
        Point2 end = new(5, 5);

        foreach (double u in new[] { 0, 0.25, 0.5, 1 })
        {
            Point2 point = LinkGeometry.PointAt(end, end, null, u);

            point.X.ShouldBe(5, 0.001);
            point.Y.ShouldBe(5, 0.001);
        }
    }

    [ Fact ]
    public void ARoutePassesThroughItsWaypoints()
    {
        Point2   child = new(0, 0);
        Point2   parent = new(300, 40);
        Point2[] route = [ new Point2(100, 90), new Point2(220, -30) ];

        Point2[] expected = [ child, route[0], route[1], parent ];
        double[] us = [ 0, 1.0 / 3, 2.0 / 3, 1 ];

        for (int i = 0; i < us.Length; i++)
        {
            Point2 point = LinkGeometry.PointAt(child, parent, route, us[i]);

            point.X.ShouldBe(expected[i].X, 0.001);
            point.Y.ShouldBe(expected[i].Y, 0.001);
        }
    }

    [ Fact ]
    public void AnEmptyRouteIsTheSingleCurve()
    {
        Point2 child = new(0, 0);
        Point2 parent = new(100, 0);

        Point2 viaNull = LinkGeometry.PointAt(child, parent, null, 0.5);
        Point2 viaEmpty = LinkGeometry.PointAt(child, parent, [], 0.5);

        viaEmpty.ShouldBe(viaNull);
        viaNull.X.ShouldBe(50, 0.001);
        viaNull.Y.ShouldBe(7.5, 0.001);
    }
}

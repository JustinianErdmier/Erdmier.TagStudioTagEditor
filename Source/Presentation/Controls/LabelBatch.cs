using Avalonia.Media.TextFormatting;

namespace Erdmier.TagStudioTagEditor.Presentation.Controls;

/// <summary>The labels of many tags as one piece of text. It is faster to draw than the labels one by one.</summary>
internal sealed class LabelBatch : IDisposable
{
    private const double CellSize = 512;

    private readonly List<GlyphRun> _runs = [];

    /// <summary>A box that holds the labels' tags, in graph coordinates.</summary>
    public Rect Bounds { get; }

    /// <summary>Puts labels that are near each other together, so that those out of view can be left out.</summary>
    /// <param name="tags">The tags.</param>
    /// <returns>The batches.</returns>
    public static IReadOnlyList<LabelBatch> Gather(IEnumerable<DrawnTag> tags)
        => [ ..tags.GroupBy(tag => (Math.Floor(tag.Centre.X / CellSize), Math.Floor(tag.Centre.Y / CellSize))).Select(cell => new LabelBatch([ ..cell ])) ];

    /// <summary>Gathers the labels' glyphs, by font: a name may hold characters that the label's own font does not.</summary>
    /// <param name="tags">The tags.</param>
    private LabelBatch(IReadOnlyList<DrawnTag> tags)
    {
        Bounds = tags.Select(tag => tag.Outline).Aggregate((a, b) => a.Union(b));

        Dictionary<GlyphTypeface, List<GlyphInfo>> fonts = [];

        foreach (DrawnTag tag in tags)
        {
            double top = tag.LabelOrigin.Y;

            foreach (TextLine line in tag.Label.TextLines)
            {
                double left = tag.LabelOrigin.X + line.Start;

                foreach (GlyphRun run in line.TextRuns.OfType<ShapedTextRun>().Select(text => text.GlyphRun))
                {
                    if (!fonts.TryGetValue(run.GlyphTypeface, out List<GlyphInfo>? glyphs))
                    {
                        fonts.Add(run.GlyphTypeface, glyphs = []);
                    }

                    // Each glyph is placed by its offset alone, so none of them moves the next one along.
                    foreach (GlyphInfo glyph in run.GlyphInfos)
                    {
                        glyphs.Add(new GlyphInfo(glyph.GlyphIndex, 0, 0, glyph.GlyphOffset + new Vector(left, top + line.Baseline)));
                        left += glyph.GlyphAdvance;
                    }
                }

                top += line.Height;
            }
        }

        foreach ((GlyphTypeface font, List<GlyphInfo> glyphs) in fonts)
        {
            _runs.Add(new GlyphRun(font, LabelFont.Size, ReadOnlyMemory<char>.Empty, glyphs, new Point(0, 0)));
        }
    }

    /// <summary>Draws the labels.</summary>
    /// <param name="context">The drawing context, already transformed by the viewport.</param>
    /// <param name="brush">The colour.</param>
    public void Draw(DrawingContext context, IImmutableBrush brush)
    {
        foreach (GlyphRun run in _runs)
        {
            context.DrawGlyphRun(brush, run);
        }
    }

    /// <summary>Frees the glyphs. A drawing that has recorded the labels keeps a share of them, so a frame still on its way to the screen is safe.</summary>
    public void Dispose()
    {
        foreach (GlyphRun run in _runs)
        {
            run.Dispose();
        }
    }
}

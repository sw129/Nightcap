namespace Nightcap;

/// <summary>Icon from Segoe Fluent Icons.</summary>
class GlyphLabel : Label
{
    public GlyphLabel(string glyph, float pt = 14f)
    {
        AutoSize = true;
        Font = Gfx.Icon(pt);
        Text = glyph;
        UseMnemonic = false;
    }
}

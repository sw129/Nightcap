namespace Nightcap;

/// <summary>Bold heading above a group of cards.</summary>
class SectionLabel : Label
{
    public SectionLabel()
    {
        AutoSize = true;
        Font = Gfx.Semibold(10.5f);
        Margin = new Padding(2, 12, 0, 6);
    }
}

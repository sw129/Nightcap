namespace Nightcap;

/// <summary>Secondary (gray) text.</summary>
class Caption : Label
{
    public Caption()
    {
        AutoSize = true;
        Margin = Padding.Empty;
        Font = Gfx.Ui(9f);
    }
}

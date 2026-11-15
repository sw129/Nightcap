namespace Nightcap;

/// <summary>Windows 11 style context menu: flat surface, rounded hover highlight, accent check marks.</summary>
sealed class MenuRenderer : ToolStripRenderer
{
    static Font? checkFont;

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) =>
        e.Graphics.Clear(Theme.MenuBg);

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(Theme.IsDark ? Theme.ControlBorder : Theme.CardBorder);
        e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;
        var g = e.Graphics;
        Gfx.Prepare(g);
        float s = e.ToolStrip?.DeviceDpi / 96f ?? 1f;
        var r = new RectangleF(4 * s, 1, e.Item.Width - 8 * s, e.Item.Height - 2);
        Gfx.FillRound(g, Theme.SubtleHover, r, 4 * s);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Theme.Fg : Theme.FgSecondary;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(Theme.Divider);
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 0, y, e.Item.Width, y);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        checkFont ??= Gfx.Icon(9f);
        TextRenderer.DrawText(e.Graphics, "", checkFont, e.ImageRectangle, Theme.Accent, Gfx.Center);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Theme.Fg;
        base.OnRenderArrow(e);
    }

    /// <summary>Spacing and rounded popup corners for a menu and all its submenus.</summary>
    public static void Style(ToolStripDropDown menu)
    {
        float s = menu.DeviceDpi / 96f;
        menu.Padding = new Padding(0, (int)(4 * s), 0, (int)(4 * s));
        menu.Opened -= OnOpened;
        menu.Opened += OnOpened;
        foreach (ToolStripItem item in menu.Items)
        {
            if (item is not ToolStripMenuItem mi) continue;
            mi.Padding = new Padding(0, (int)(4 * s), 0, (int)(4 * s));
            if (mi.HasDropDownItems) Style(mi.DropDown);
        }
    }

    static void OnOpened(object? sender, EventArgs e)
    {
        if (sender is ToolStripDropDown dd) Native.SetCorners(dd.Handle, Native.CornerRoundSmall);
    }
}

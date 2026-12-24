// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Gui;

/// <summary>Group box with a subtle palette-driven border and crisp title.</summary>
internal sealed class ThemedGroupBox : GroupBox
{
    private ThemePalette _palette = ThemePalette.Light;

    public ThemedGroupBox()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
    }

    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.WindowBackground;
        ForeColor = palette.Text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var bounds = ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var graphics = e.Graphics;
        using (var background = new SolidBrush(_palette.WindowBackground))
            graphics.FillRectangle(background, bounds);

        var top = Font.Height / 2;
        const int textX = 6;
        const int textGap = 4;
        var textWidth = 0;
        if (!string.IsNullOrEmpty(Text))
        {
            textWidth = TextRenderer.MeasureText(
                graphics,
                Text,
                Font,
                new Size(Math.Max(0, bounds.Width - textX * 2), Font.Height),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
        }

        using (var border = new Pen(_palette.GroupBorder))
        {
            var leftEnd = Math.Max(0, textX - textGap);
            graphics.DrawLine(border, 0, top, leftEnd, top);

            var rightStart = textWidth > 0
                ? Math.Min(bounds.Width - 1, textX + textWidth + textGap)
                : bounds.Width - 1;
            graphics.DrawLine(border, rightStart, top, bounds.Width - 1, top);
            graphics.DrawLine(border, 0, top, 0, bounds.Height - 1);
            graphics.DrawLine(border, bounds.Width - 1, top, bounds.Width - 1, bounds.Height - 1);
            graphics.DrawLine(border, 0, bounds.Height - 1, bounds.Width - 1, bounds.Height - 1);
        }

        if (!string.IsNullOrEmpty(Text))
        {
            var textBounds = new Rectangle(textX, 0, Math.Min(textWidth + 2, bounds.Width - textX), Font.Height);
            TextRenderer.DrawText(
                graphics,
                Text,
                Font,
                textBounds,
                _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}

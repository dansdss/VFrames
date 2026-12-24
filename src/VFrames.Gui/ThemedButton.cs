// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Gui;

/// <summary>Flat square button drawn directly from the active <see cref="ThemePalette"/>.</summary>
internal sealed class ThemedButton : Button
{
    private readonly bool _accent;
    private ThemePalette _palette = ThemePalette.Light;
    private bool _hovered;
    private bool _pressed;
    private bool _spacePressed;

    public ThemedButton(bool accent = false)
    {
        _accent = accent;
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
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
        SyncColors();
        Invalidate();
    }

    private Color FillColor()
    {
        if (!Enabled)
            return _accent ? _palette.AccentDisabledBackground : _palette.ButtonDisabledBackground;
        if (_pressed || _spacePressed)
            return _accent ? _palette.AccentPressed : _palette.ButtonPressed;
        if (_hovered)
            return _accent ? _palette.AccentHover : _palette.ButtonHover;
        return _accent ? _palette.AccentBackground : _palette.ButtonBackground;
    }

    private Color BorderColor()
    {
        if (!Enabled)
            return _accent ? _palette.AccentDisabledBorder : _palette.ButtonDisabledBorder;
        return _accent ? _palette.AccentBorder : _palette.ButtonBorder;
    }

    private Color TextColor()
    {
        if (!Enabled)
            return _accent ? _palette.AccentDisabledText : _palette.ButtonDisabledText;
        return _accent ? _palette.AccentText : _palette.ButtonText;
    }

    private void SyncColors()
    {
        BackColor = FillColor();
        ForeColor = TextColor();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _hovered = false;
            _pressed = false;
            _spacePressed = false;
        }
        SyncColors();
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _pressed = false;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space)
        {
            _spacePressed = true;
            Invalidate();
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.Space)
        {
            _spacePressed = false;
            Invalidate();
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _spacePressed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var bounds = ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var fill = FillColor();
        var border = BorderColor();
        var text = TextColor();

        using (var fillBrush = new SolidBrush(fill))
            e.Graphics.FillRectangle(fillBrush, bounds);

        using (var borderPen = new Pen(border))
            e.Graphics.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            bounds,
            text,
            TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix);

        if (Focused && ShowFocusCues && Enabled)
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(bounds, -3, -3), text, fill);
    }
}

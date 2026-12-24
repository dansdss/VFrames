// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

namespace VFrames.Gui;

/// <summary>Numeric input whose unavailable state uses a custom dim text colour.</summary>
internal sealed class ThemedNumericUpDown : NumericUpDown
{
    private ThemePalette _palette = ThemePalette.Light;
    private bool _active = true;

    public ThemedNumericUpDown()
    {
        BorderStyle = BorderStyle.Fixed3D;
    }

    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette;
        BorderStyle = palette.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
        SyncAppearance();
    }

    /// <summary>Marks the field available or unavailable without letting Windows grey the text.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        SyncAppearance();
    }

    private void SyncAppearance()
    {
        BackColor = _palette.InputBackground;
        ForeColor = _active ? _palette.InputText : _palette.DisabledInputText;
        ReadOnly = !_active;
        InterceptArrowKeys = _active;
        TabStop = _active;

        foreach (Control child in Controls)
        {
            if (child is TextBoxBase)
                child.Enabled = true;
            else
                child.Enabled = _active;
        }

        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SyncAppearance();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (!_active)
            return;

        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!_active && e.KeyCode is Keys.Up or Keys.Down)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        base.OnKeyDown(e);
    }
}

// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.ComponentModel;

namespace VFrames.Gui;

/// <summary>List box that shows a centred hint while it has no items.</summary>
internal sealed class HintListBox : ListBox
{
    private const int WmPaint = 0x000F;
    private string _hint = string.Empty;
    private Color _hintColor = SystemColors.GrayText;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Hint
    {
        get => _hint;
        set
        {
            var next = value ?? string.Empty;
            if (string.Equals(_hint, next, StringComparison.Ordinal))
                return;
            _hint = next;
            if (Items.Count == 0)
                Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HintColor
    {
        get => _hintColor;
        set
        {
            if (_hintColor == value)
                return;
            _hintColor = value;
            if (Items.Count == 0)
                Invalidate();
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPaint && Items.Count == 0 && !string.IsNullOrEmpty(_hint) && IsHandleCreated)
            DrawHint();
    }

    private void DrawHint()
    {
        using var graphics = Graphics.FromHwnd(Handle);
        var bounds = ClientRectangle;
        bounds.Inflate(-12, -8);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        TextRenderer.DrawText(
            graphics,
            _hint,
            Font,
            bounds,
            _hintColor,
            TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.WordBreak |
            TextFormatFlags.TextBoxControl |
            TextFormatFlags.NoPrefix);
    }
}

// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Runtime.InteropServices;

namespace VFrames.Gui;

/// <summary>Maps controls to the colours of a <see cref="ThemePalette"/> preset.</summary>
internal static class AppTheme
{
    public static void Apply(Control root, ThemePalette palette)
    {
        ApplyToControl(root, palette);

        // NumericUpDown owns internal edit/spin children; ThemedNumericUpDown colours them itself.
        if (root is NumericUpDown)
            return;

        foreach (Control child in root.Controls)
            Apply(child, palette);
    }

    public static void ApplyWindowFrame(Form form, ThemePalette palette)
    {
        if (!form.IsHandleCreated)
            return;

        var value = palette.IsDark ? 1 : 0;
        if (DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int)) != 0)
            DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
    }

    public static void ApplyNativeTheme(Control root, ThemePalette palette)
    {
        if (root.IsHandleCreated)
        {
            if (root is NumericUpDown)
            {
                SetWindowTheme(root.Handle, palette.IsDark ? "DarkMode_CFD" : "Explorer", null);
                foreach (Control child in root.Controls)
                {
                    if (child.IsHandleCreated)
                        SetWindowTheme(child.Handle, palette.IsDark ? "DarkMode_Explorer" : "Explorer", null);
                }
            }
            else if (root is ComboBox or TextBox or ListBox or RichTextBox or ProgressBar)
            {
                var theme = palette.IsDark
                    ? root is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer"
                    : "Explorer";
                SetWindowTheme(root.Handle, theme, null);
            }
        }

        foreach (Control child in root.Controls)
            ApplyNativeTheme(child, palette);
    }

    private static void ApplyToControl(Control control, ThemePalette palette)
    {
        switch (control)
        {
            case Form:
            case TableLayoutPanel:
            case FlowLayoutPanel:
            case Panel:
                control.BackColor = palette.WindowBackground;
                control.ForeColor = palette.Text;
                break;

            case ThemedGroupBox groupBox:
                groupBox.ApplyPalette(palette);
                break;

            case GroupBox:
                control.BackColor = palette.WindowBackground;
                control.ForeColor = palette.Text;
                break;

            case Label:
                control.BackColor = Color.Transparent;
                control.ForeColor = palette.Text;
                break;

            case ThemedButton button:
                button.ApplyPalette(palette);
                break;

            case HintListBox hintList:
                ApplyListBox(hintList, palette);
                hintList.HintColor = palette.MutedText;
                break;

            case ListBox listBox:
                ApplyListBox(listBox, palette);
                break;

            case RichTextBox richTextBox:
                richTextBox.BackColor = palette.InputBackground;
                richTextBox.ForeColor = palette.Text;
                richTextBox.BorderStyle = palette.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;

            case TextBox textBox:
                textBox.BackColor = palette.InputBackground;
                textBox.ForeColor = palette.InputText;
                textBox.BorderStyle = palette.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;

            case ComboBox comboBox:
                comboBox.BackColor = palette.InputBackground;
                comboBox.ForeColor = palette.InputText;
                break;

            case ThemedNumericUpDown themedNumeric:
                themedNumeric.ApplyPalette(palette);
                break;

            case NumericUpDown numericUpDown:
                numericUpDown.BackColor = palette.InputBackground;
                numericUpDown.ForeColor = palette.InputText;
                numericUpDown.BorderStyle = palette.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;

            case ProgressBar:
                control.BackColor = palette.ProgressBackground;
                control.ForeColor = palette.ProgressForeground;
                break;
        }
    }

    private static void ApplyListBox(ListBox listBox, ThemePalette palette)
    {
        listBox.BackColor = palette.InputBackground;
        listBox.ForeColor = palette.InputText;
        listBox.BorderStyle = palette.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);
}

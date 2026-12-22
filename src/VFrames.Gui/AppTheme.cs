// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 dansdss

using System.Runtime.InteropServices;

namespace VFrames.Gui;

/// <summary>Applies the light or dark colour palette to the WinForms controls.</summary>
internal static class AppTheme
{
    public static readonly Color DarkBackground = Color.FromArgb(30, 30, 30);
    public static readonly Color DarkInputBackground = Color.FromArgb(45, 45, 48);
    public static readonly Color DarkButtonBackground = Color.FromArgb(51, 51, 55);
    public static readonly Color DarkButtonHover = Color.FromArgb(63, 63, 70);
    public static readonly Color DarkButtonPressed = Color.FromArgb(37, 37, 38);
    public static readonly Color DarkBorder = Color.FromArgb(90, 90, 95);
    public static readonly Color DarkText = Color.FromArgb(240, 240, 240);
    public static readonly Color DarkMutedText = Color.FromArgb(170, 170, 170);
    public static readonly Color DarkAccent = Color.FromArgb(0, 120, 215);

    public static void Apply(Control root, bool dark)
    {
        ApplyToControl(root, dark);
        foreach (Control child in root.Controls)
            Apply(child, dark);
    }

    public static void ApplyWindowFrame(Form form, bool dark)
    {
        if (!form.IsHandleCreated)
            return;

        var value = dark ? 1 : 0;
        if (DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int)) != 0)
            DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
    }

    public static void ApplyNativeTheme(Control root, bool dark)
    {
        if (root is Button && root.IsHandleCreated && !dark)
            SetWindowTheme(root.Handle, string.Empty, null);

        if ((root is ComboBox or TextBox or ListBox or NumericUpDown or ProgressBar) && root.IsHandleCreated)
        {
            var theme = dark
                ? root is ComboBox or NumericUpDown ? "DarkMode_CFD" : "DarkMode_Explorer"
                : "Explorer";
            SetWindowTheme(root.Handle, theme, null);
        }

        foreach (Control child in root.Controls)
            ApplyNativeTheme(child, dark);
    }

    private static void ApplyToControl(Control control, bool dark)
    {
        switch (control)
        {
            case Form:
                control.BackColor = dark ? DarkBackground : SystemColors.Control;
                control.ForeColor = dark ? DarkText : SystemColors.ControlText;
                break;

            case GroupBox:
                control.BackColor = dark ? DarkBackground : SystemColors.Control;
                control.ForeColor = dark ? DarkText : SystemColors.ControlText;
                break;

            case Label:
                control.BackColor = Color.Transparent;
                control.ForeColor = dark ? DarkText : SystemColors.ControlText;
                break;

            case Button button:
                if (dark)
                {
                    button.UseVisualStyleBackColor = false;
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 1;
                    button.FlatAppearance.BorderColor = DarkBorder;
                    button.FlatAppearance.MouseOverBackColor = DarkButtonHover;
                    button.FlatAppearance.MouseDownBackColor = DarkButtonPressed;
                    button.BackColor = DarkButtonBackground;
                    button.ForeColor = DarkText;
                }
                else
                {
                    button.UseVisualStyleBackColor = true;
                    button.FlatStyle = FlatStyle.Standard;
                    button.BackColor = SystemColors.Control;
                    button.ForeColor = SystemColors.ControlText;
                }
                break;

            case TextBox:
            case ListBox:
                control.BackColor = dark ? DarkInputBackground : SystemColors.Window;
                control.ForeColor = dark ? DarkText : SystemColors.WindowText;
                if (control is TextBox tb)
                    tb.BorderStyle = dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                else if (control is ListBox lb)
                    lb.BorderStyle = dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;

            case ComboBox comboBox:
                comboBox.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;
                comboBox.BackColor = dark ? DarkInputBackground : SystemColors.Window;
                comboBox.ForeColor = dark ? DarkText : SystemColors.WindowText;
                break;

            case NumericUpDown numericUpDown:
                numericUpDown.BackColor = dark ? DarkInputBackground : SystemColors.Window;
                numericUpDown.ForeColor = dark ? DarkText : SystemColors.WindowText;
                numericUpDown.BorderStyle = dark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                break;

            case ProgressBar:
                control.BackColor = dark ? DarkInputBackground : SystemColors.Control;
                control.ForeColor = dark ? DarkAccent : SystemColors.Highlight;
                break;

            case TableLayoutPanel:
            case FlowLayoutPanel:
            case Panel:
                control.BackColor = dark ? DarkBackground : SystemColors.Control;
                control.ForeColor = dark ? DarkText : SystemColors.ControlText;
                break;
        }
    }

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);
}

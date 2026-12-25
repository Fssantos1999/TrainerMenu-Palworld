namespace TrainerMenuExternal;

internal static class DarkAmber
{
    internal static readonly Color Canvas = Color.FromArgb(0x0E, 0x0E, 0x0F);
    internal static readonly Color Rail = Color.FromArgb(0x13, 0x13, 0x14);
    internal static readonly Color Surface = Color.FromArgb(0x1A, 0x1A, 0x1B);
    internal static readonly Color Raised = Color.FromArgb(0x24, 0x24, 0x25);
    internal static readonly Color Outline = Color.FromArgb(0x50, 0x50, 0x52);
    internal static readonly Color Gold = Color.FromArgb(0xFF, 0xB6, 0x29);
    internal static readonly Color Highlight = Color.FromArgb(0xFF, 0xCE, 0x69);
    internal static readonly Color Selection = Color.FromArgb(0x49, 0x35, 0x15);
    internal static readonly Color Tint = Color.FromArgb(0x33, 0x2A, 0x19);
    internal static readonly Color Hover = Color.FromArgb(0x35, 0x35, 0x36);
    internal static readonly Color GoldHover = Color.FromArgb(0x59, 0x40, 0x1A);
    internal static readonly Color Disabled = Color.FromArgb(0x29, 0x29, 0x2A);
    internal static readonly Color Ink = Color.FromArgb(0xF7, 0xF7, 0xF6);
    internal static readonly Color Muted = Color.FromArgb(0xBC, 0xBC, 0xBD);

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
    private static extern int SetWindowTheme(IntPtr handle, string theme, string? parts);

    internal static void StyleNativeControls(Control root)
    {
        foreach (Control control in root.Controls)
        {
            if (control is ComboBox or ListBox or TextBox or ScrollableControl { AutoScroll: true })
            {
                if (control is ComboBox combo && combo.DrawMode == DrawMode.Normal)
                {
                    combo.BackColor = Raised;
                    combo.ForeColor = Ink;
                }
                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) && !SystemInformation.HighContrast)
                {
                    control.HandleCreated += ApplyNativeTheme;
                    if (control.IsHandleCreated) ApplyNativeTheme(control, EventArgs.Empty);
                }
            }
            if (control.HasChildren) StyleNativeControls(control);
        }
    }

    private static void ApplyNativeTheme(object? sender, EventArgs args)
    {
        if (sender is Control control)
            SetWindowTheme(control.Handle, control is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer", null);
    }
}

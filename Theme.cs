namespace DesktopCritters;

public static class Theme
{
    static readonly string[] Keys = ["Night", "Dusk", "Hover", "Peri", "Pink", "Ink", "Dim", "Code", "Bye", "Thumb"];
    static readonly string[] Light = ["#FFF6FB", "#F0EAFF", "#FFE1EF", "#7A64DB", "#FFB3D4", "#4A3F6B", "#75698F", "#A81C6E", "#B5296A", "#D9C6F2"];
    static readonly string[] Dark = ["#241F3A", "#3A3358", "#4A3F6B", "#B9A8FF", "#FFB3D4", "#FBEFFF", "#B9AFD6", "#FFB3E0", "#FF9CC8", "#6B5E96"];

    public static void Apply(bool dark)
    {
        for (var i = 0; i < Keys.Length; i++)
            Application.Current.Resources[Keys[i]] = new SolidColorBrush((Color)ColorConverter.ConvertFromString((dark ? Dark : Light)[i]));
    }

    // Puts the window's bottom-right corner at a spot, but always fully on that monitor.
    public static void Place(Window window, double x, double y)
    {
        if (!window.IsVisible) { window.Left = -9999; window.Show(); }
        window.UpdateLayout();
        var area = Native.WorkArea(x - 1, y - 1);
        window.Left = Math.Max(area.Left, Math.Min(x, area.Right) - window.ActualWidth);
        window.Top = Math.Max(area.Top, Math.Min(y, area.Bottom) - window.ActualHeight);
        window.Activate();
    }
}

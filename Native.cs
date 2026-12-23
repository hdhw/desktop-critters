using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace DesktopCritters;

// The app is system-DPI aware, so one scale converts between Windows pixels and WPF units everywhere.
public static class Native
{
    [StructLayout(LayoutKind.Sequential)] struct Spot { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Box { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Monitor { public int Size; public Box Screen, Work; public int Flags; }
    [StructLayout(LayoutKind.Sequential)] struct LastInput { public uint Size, Time; }

    [DllImport("user32.dll")] static extern bool GetCursorPos(out Spot spot);
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(Spot spot, int flags);
    [DllImport("user32.dll")] static extern nint MonitorFromWindow(nint window, int flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(nint monitor, ref Monitor info);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32.dll")] static extern nint SetWindowLongPtrW(nint window, int index, nint value);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern nint GetDC(nint window);
    [DllImport("user32.dll")] static extern int ReleaseDC(nint window, nint context);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int process);
    [DllImport("gdi32.dll")] static extern nint CreateCompatibleDC(nint context);
    [DllImport("gdi32.dll")] static extern nint CreateCompatibleBitmap(nint context, int width, int height);
    [DllImport("gdi32.dll")] static extern nint SelectObject(nint context, nint item);
    [DllImport("gdi32.dll")] static extern bool BitBlt(nint target, int x, int y, int width, int height, nint source, int left, int top, uint mode);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint item);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(nint context);

    static readonly double Scale = GetSystemMetrics(0) / SystemParameters.PrimaryScreenWidth;

    public static Point Cursor { get { GetCursorPos(out var spot); return new(spot.X / Scale, spot.Y / Scale); } }

    public static double IdleSeconds
    {
        get
        {
            var info = new LastInput { Size = 8 };
            GetLastInputInfo(ref info);
            return unchecked((uint)Environment.TickCount - info.Time) / 1000.0;
        }
    }

    static Monitor Info(nint handle)
    {
        var info = new Monitor { Size = Marshal.SizeOf<Monitor>() };
        GetMonitorInfoW(handle, ref info);
        return info;
    }

    public static Rect WorkArea(double x, double y)
    {
        var work = Info(MonitorFromPoint(new Spot { X = (int)(x * Scale), Y = (int)(y * Scale) }, 2)).Work;
        return new(work.Left / Scale, work.Top / Scale, (work.Right - work.Left) / Scale, (work.Bottom - work.Top) / Scale);
    }

    public static void Move(nint window, double x, double y) =>
        SetWindowPos(window, 0, (int)Math.Round(x * Scale), (int)Math.Round(y * Scale), 0, 0, 0x0001 | 0x0004 | 0x0010);

    // Puts a window in front of the other always-on-top ones.
    public static void Raise(nint window) => SetWindowPos(window, -1, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);

    // Keeps the pet out of Alt+Tab and stops clicks on it from stealing focus. Clicks pass through a ghost.
    public static void MakePet(nint window, bool ghost = false) => SetWindowLongPtrW(window, -20, GetWindowLongPtrW(window, -20) | 0x80 | 0x08000000 | (ghost ? 0x20 : 0));

    public static byte[] ScreenJpeg()
    {
        var area = Info(MonitorFromWindow(GetForegroundWindow(), 2)).Screen;
        int width = area.Right - area.Left, height = area.Bottom - area.Top;
        nint screen = GetDC(0), context = CreateCompatibleDC(screen), bitmap = CreateCompatibleBitmap(screen, width, height);
        var before = SelectObject(context, bitmap);
        try
        {
            if (!BitBlt(context, 0, 0, width, height, screen, area.Left, area.Top, 0x00CC0020)) throw new InvalidOperationException("The screen couldn't be captured.");
            SelectObject(context, before);
            var image = Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(new TransformedBitmap(image, new ScaleTransform(1280.0 / width, 1280.0 / width))));
            using var memory = new MemoryStream();
            encoder.Save(memory);
            return memory.ToArray();
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(context);
            ReleaseDC(0, screen);
        }
    }
}

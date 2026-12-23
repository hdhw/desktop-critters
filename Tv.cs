using System.Globalization;
using System.Windows.Interop;

namespace DesktopCritters;

public sealed class TvView : FrameworkElement
{
    const double Px = Pet.Px, W = Studio.Wide, H = Studio.Tall, Side = 15, Top = 65, Bottom = 10, Strip = 25;
    static readonly Typeface Font = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    static readonly Brush Case = Paint("#ff8fbd"), Edge = Paint("#c9568a"), Shine = Paint("#ffc0da"), Dark = Paint("#1c1b3a"), White = Paint("#ffffff"), Gold = Paint("#ffd75e"), Red = Paint("#ff4d6a"), Gray = Paint("#8c88a8");
    Screen? drawn;

    public TvView()
    {
        (Width, Height) = (W, H);
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
    }

    static Brush Paint(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    public void Show(Screen screen)
    {
        if (screen == drawn) return;
        drawn = screen;
        InvalidateVisual();
    }

    static FormattedText Words(string text, double size, Brush brush) => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, brush, 1.25) { MaxTextWidth = W - 60, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };

    protected override void OnRender(DrawingContext dc)
    {
        if (drawn is not { } screen) return;
        void Block(double x, double y, double w, double h, Brush brush) => dc.DrawRectangle(brush, null, new Rect(x, y, w, h));
        dc.PushTransform(new ScaleTransform(screen.Open, screen.Open, W / 2, H));
        for (var i = 0; i < 6; i++)
        {
            Block(W / 2 - 15 - i * Px * 1.6, 30 - i * Px, Px * 1.6, Px * 1.4, Edge);
            Block(W / 2 + 7 + i * Px * 1.6, 30 - i * Px, Px * 1.6, Px * 1.4, Edge);
        }
        Block(W / 2 - 70, 0, 10, 10, Gold);
        Block(W / 2 + 60, 0, 10, 10, Gold);

        // Stepped corners keep the case as chunky as the critters.
        Block(Px, 35, W - 2 * Px, H - 35, Edge);
        Block(0, 35 + Px, W, H - 35 - Px, Edge);
        Block(Px, 35 + Px, W - 2 * Px, H - 35 - 2 * Px, Case);
        Block(2 * Px, 35 + Px, W - 4 * Px, Px, Shine);

        var inside = new Rect(Side, Top, W - 2 * Side, H - Top - Bottom);
        if (screen.Broken) Static(Block, inside, screen.Tick);
        else
        {
            Block(inside.X, inside.Y, inside.Width, inside.Height, Paint(screen.Show.Wall));
            var ink = Paint(screen.Show.Ink);
            for (var row = 0; row < 3; row++)
                for (var c = 0; c < 9 - row % 2; c++)
                    for (var y = 0; y < 5; y++)
                        for (var x = 0; x < 5; x++)
                            if (screen.Show.Icon[y][x] == 'K') Block(inside.X + 15 + c * 70 + row % 2 * 35 + x * Px, inside.Y + 38 + row * 48 + y * Px, Px, Px, ink);
            Block(inside.X, inside.Bottom - 25, inside.Width, 25, Paint(screen.Show.Floor));
        }
        if (screen.Caption != "")
        {
            Block(inside.X, inside.Y, inside.Width, Strip, Dark);
            var words = Words(screen.Caption, 13.5, White);
            dc.DrawText(words, new Point(W / 2 - words.Width / 2, inside.Y + 3));
        }
        var title = Words(screen.Show.Title, 14, Dark);
        dc.DrawText(title, new Point(W / 2 - title.Width / 2, 43));
        Block(20, 48, 10, 10, screen.Broken || screen.Tick % 2 == 0 ? Edge : Red);
        dc.DrawText(Words(screen.Broken ? "OOPS" : "LIVE", 11, Dark), new Point(35, 45));
        Block(W - 30, 48, 10, 10, Gold);
        Block(W - 45, 48, 10, 10, Edge);
        dc.Pop();
    }

    // A little TV tuned to the show, or to static for a surprise.
    public static ImageSource Icon(Show? show)
    {
        var picture = new DrawingGroup();
        RenderOptions.SetEdgeMode(picture, EdgeMode.Aliased);
        using (var dc = picture.Open())
        {
            void Block(double x, double y, double w, double h, Brush brush) => dc.DrawRectangle(brush, null, new Rect(x, y, w, h));
            foreach (var (x, y) in new[] { (6, 0), (7, 1), (8, 2), (13, 0), (12, 1), (11, 2) }) Block(x, y, 1, 1, Edge);
            Block(0, 3, 20, 12, Edge);
            Block(1, 4, 18, 10, Case);
            Block(2, 5, 16, 8, show == null ? Gray : Paint(show.Wall));
            if (show == null) for (var i = 0; i < 32; i++) Block(2 + i * 7 % 16, 5 + i / 4, 1, 1, i % 2 == 0 ? Dark : White);
            else
                for (var y = 0; y < 5; y++)
                    for (var x = 0; x < 5; x++)
                        if (show.Icon[y][x] == 'K') Block(7.5 + x, 6.5 + y, 1.04, 1.04, Paint(show.Floor));
        }
        picture.Freeze();
        var icon = new DrawingImage(picture);
        icon.Freeze();
        return icon;
    }

    static void Static(Action<double, double, double, double, Brush> block, Rect inside, int tick)
    {
        block(inside.X, inside.Y, inside.Width, inside.Height, Gray);
        var noise = new Random(tick);
        for (var i = 0; i < 260; i++) block(inside.X + noise.Next((int)inside.Width / 10) * 10, inside.Y + noise.Next((int)inside.Height / 5) * 5, 10, 5, i % 2 == 0 ? Dark : White);
    }
}

// Sits behind the critters, and clicks go straight through it.
public sealed class TvWindow : Window
{
    readonly TvView view = new();

    public TvWindow()
    {
        (Title, Content) = ("Critter TV", view);
        (WindowStyle, AllowsTransparency, Background, Topmost) = (WindowStyle.None, true, null, true);
        (ShowInTaskbar, ShowActivated, ResizeMode, SizeToContent, IsHitTestVisible) = (false, false, ResizeMode.NoResize, SizeToContent.WidthAndHeight, false);
        Native.MakePet(new WindowInteropHelper(this).EnsureHandle(), true);
    }

    // Answers whether it just appeared, so the critters can be put in front of it.
    public bool Show(Screen? screen)
    {
        if (screen is not { } now) { if (IsVisible) Hide(); return false; }
        view.Show(now);
        if (IsVisible) return false;
        (Left, Top) = (now.Spot.X, now.Spot.Y);
        Show();
        return true;
    }
}

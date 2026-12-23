using System.Globalization;

namespace DesktopCritters;

public sealed class PetView : FrameworkElement
{
    const double Px = Pet.Px, W = Pet.W, H = Pet.H;
    static readonly Dictionary<Color, Brush> Brushes = [];
    static readonly Brush Dark = Paint("#1c1b3a"), White = Paint("#ffffff"), Pink = Paint("#ff9ecb"), Gold = Paint("#ffd75e"), Lilac = Paint("#a98bff"), Shade = Paint("#38201c40");
    static readonly Pen Outline = Frozen(new Pen(Pink, 2.5));
    static readonly Typeface Font = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    static readonly string[] Heart = ["K.K", "KKK", ".K."], Note = [".KK", ".K.", "KK."], Star = [".K.", "KKK", ".K."], Droplet = [".K.", "KKK", "KKK"], Flame = [".K.", "KK.", "KKK"];
    static readonly Brush Rain = Paint("#6fc3ff"), Fire = Paint("#ff8a3d"), InkBlot = Paint("#4b4a7d"), Dish = Paint("#ff8fbd"), Rim = Paint("#c9568a"), Dust = Paint("#f6effa"), DustEdge = Paint("#b9a8d0"), Film = Paint("#50c9efff"), Stem = Paint("#6fc97f");
    static readonly Pen Rainbow = Frozen(new Pen(Paint("#9fb8ff"), 1.5));

    // Critters stay crisp without smoothing, while the speech bubble and shadow need it.
    readonly DrawingVisual shadow = new(), sprite = new(), bubble = new();
    Pose? drawn;
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource, object> HeadTops = [];

    public PetView()
    {
        (Width, Height) = (W, H);
        RenderOptions.SetEdgeMode(sprite, EdgeMode.Aliased);
        foreach (var layer in new[] { shadow, sprite, bubble }) AddVisualChild(layer);
    }

    protected override int VisualChildrenCount => 3;
    protected override Visual GetVisualChild(int index) => index switch { 0 => shadow, 1 => sprite, _ => bubble };

    static T Frozen<T>(T item) where T : Freezable { item.Freeze(); return item; }
    static Brush Paint(string color) => Paint((Color)ColorConverter.ConvertFromString(color));
    static Brush Paint(Color color) => Brushes.TryGetValue(color, out var brush) ? brush : Brushes[color] = Frozen(new SolidColorBrush(color));

    public void Show(Pose pose, BitmapSource? picture = null)
    {
        if (pose == drawn) return;
        drawn = pose;
        using (var dc = shadow.RenderOpen())
            if (pose.Shadow) dc.DrawEllipse(Shade, null, new Point(W / 2, H - 3), Math.Max(12, 40 * pose.Wide - pose.Lift * 0.6), 3);
        using (var dc = sprite.RenderOpen())
        {
            var look = picture == null ? Critter.All.First(c => c.Name == pose.Name) : null;
            dc.PushTransform(new MatrixTransform(Placement(pose, look?.Outline ?? Corners(Fit(picture!)))));
            if (picture != null) DrawPicture(dc, pose, picture);
            else DrawCritter(dc, pose, look!);
            dc.Pop();
            DrawFx(dc, pose);
            if (pose.Bowl > 0) DrawBowl(dc, pose);
        }
        using (var dc = bubble.RenderOpen())
        {
            if (pose.Fx == Fx.Cloud) DrawCloud(dc, pose);
            if (pose.Text != "") DrawBubble(dc, pose);
        }
    }

    // Critters are drawn on a 20x15 grid, then squashed, spun around their middle, and set down on the floor.
    static Matrix Placement(Pose pose, Point[] outline)
    {
        var place = new Matrix(Px, 0, 0, Px, -10 * Px, -15 * Px);
        place.Scale(pose.Flip ? -pose.Wide : pose.Wide, pose.Tall);
        place.RotateAt(pose.Angle, 0, -7.5 * Px);
        // When tilted, whichever part hangs lowest touches the floor.
        var lowest = pose.Angle == 0 ? 0 : outline.Max(p => place.Transform(p).Y);
        place.Translate(W / 2, H - 2 - pose.Lift - lowest);
        return place;
    }

    static Point[] Corners(Rect box) => [box.TopLeft, box.TopRight, box.BottomLeft, box.BottomRight];

    static Rect Fit(BitmapSource picture)
    {
        var fit = Math.Min(20.0 / picture.PixelWidth, 15.0 / picture.PixelHeight);
        double wide = picture.PixelWidth * fit, tall = picture.PixelHeight * fit;
        return new Rect(10 - wide / 2, 15 - tall, wide, tall);
    }

    static void DrawPicture(DrawingContext dc, Pose pose, BitmapSource picture)
    {
        var box = Fit(picture);
        var wiggle = pose.Lean * 0.5 + (pose.Stride >= 0 ? Sway(pose.Stride) : pose.Mood == Mood.Scared ? Sway(pose.Flail) * 0.5 : 0);
        dc.DrawImage(picture, Rect.Offset(box, wiggle, 0));
        // Nobody knows where a picture's face is, so pictures only wear hats.
        foreach (var hat in Item.Worn(pose.Outfit).Where(i => i.Slot == Slot.Head))
            hat.Draw((x, y, w, h, brush) => dc.DrawRectangle(brush, null, new Rect(x, y, w, h)), 10 + wiggle, box.Top + box.Height * HeadTop(picture) + 0.8 - hat.Art.Length);
    }

    // How far down the picture its middle starts, from 0 to 1.
    static double HeadTop(BitmapSource picture)
    {
        if (HeadTops.TryGetValue(picture, out var known)) return (double)known;
        var pixels = new FormatConvertedBitmap(picture, PixelFormats.Bgra32, null, 0);
        var column = new byte[picture.PixelHeight * 4];
        pixels.CopyPixels(new Int32Rect(picture.PixelWidth / 2, 0, 1, picture.PixelHeight), column, 4, 0);
        var top = Math.Max(0, Enumerable.Range(0, picture.PixelHeight).FirstOrDefault(y => column[y * 4 + 3] > 128)) / (double)picture.PixelHeight;
        HeadTops.Add(picture, top);
        return top;
    }

    static int Sway(int step) => (step % 4) switch { 1 => 1, 3 => -1, _ => 0 };

    static void DrawCritter(DrawingContext dc, Pose pose, Critter look)
    {
        double Shift(double y) => pose.Lean * (15 - y) / 15;
        void Block(double x, double y, double w, double h, Brush brush) => dc.DrawRectangle(brush, null, new Rect(x + Shift(y), y, w, h));
        Brush Ink(char key) => Paint(look.Colors[key]);
        var scared = pose.Mood == Mood.Scared;

        if (look.Tail)
        {
            Block(19, 10, 3, 1, Ink('O'));
            Block(21, 5, 2, 6, Ink(pose.Glow ? 'O' : 'P'));
        }
        // Cells overlap a little so no seams show while a critter is stretched or spinning.
        for (var y = 0; y < 15; y++)
        {
            var row = look.Sprite[y];
            var shift = scared && y is < 4 or >= 12 ? Sway(pose.Flail + y / 4) : pose.Stride >= 0 && y < 5 ? Sway(pose.Stride) : 0;
            for (var x = 0; x < 20;)
            {
                double Step(int at) => look.Feet && y == 14 && (scared || pose.Stride >= 0 && at < 10 == pose.Stride < 2) ? -1 : 0;
                char Key(int at) => row[at] switch { 'A' when pose.Glow => 'B', 'E' or 'W' or 'M' => 'P', var key => key };
                var from = x;
                var key = Key(from);
                while (++x < 20 && Key(x) == key && Step(x) == Step(from)) { }
                if (key != '.') Block(from + shift, y + Step(from), x - from + 0.06, 1.1, Ink(key));
            }
        }
        DrawFace(Block, pose, look);
        DrawOutfit(Block, pose, look);
    }

    static void DrawOutfit(Action<double, double, double, double, Brush> block, Pose pose, Critter look)
    {
        var worn = Item.Worn(pose.Outfit);
        if (pose.Mood == Mood.Cool) worn = worn.Where(i => i.Slot != Slot.Face).Append(Item.All.First(i => i.Name == "Shades"));
        var eyes = look.Eyes.ToArray();
        var middle = eyes.Average() + 1;
        foreach (var item in worn)
        {
            if (item.Slot == Slot.Head)
            {
                // Hats sit just below the top of the head, but never over the eyes.
                var top = Array.FindIndex(look.Sprite, row => row[(int)middle] != '.');
                item.Draw(block, middle, Math.Min(top + 0.8, look.EyeRow - 1) - item.Art.Length);
            }
            else if (item.Slot == Slot.Neck) item.Draw(block, middle, Math.Min((look.Mouth?.Y ?? look.EyeRow + 3) + 1.6, 14.0 - item.Art.Length + 1));
            else
            {
                block(eyes[0] + 2, look.EyeRow + 0.4, eyes[1] - eyes[0] - 2, 0.6, item.Name == "Specs" ? Gold : item.Name == "Shades" ? Dark : Dish);
                foreach (var x in eyes) item.Draw(block, x + 1, look.EyeRow + 1 - item.Art.Length / 2.0);
            }
        }
    }

    static void DrawFace(Action<double, double, double, double, Brush> block, Pose pose, Critter look)
    {
        double y = look.EyeRow, side = pose.Flip ? -pose.LookX : pose.LookX;
        foreach (var x in look.Eyes)
        {
            switch (pose.Mood)
            {
                case Mood.Open:
                    block(x + side * 0.5, y - 0.5 + pose.LookY * 0.4, 2, 2.8, Dark);
                    block(x + 0.9 + side, y - 0.2 + pose.LookY, 0.9, 0.9, White);
                    block(x + 0.3 + side, y + 1.4 + pose.LookY * 0.6, 0.5, 0.5, White);
                    break;
                case Mood.Scared:
                    block(x - 0.3, y - 0.7, 2.6, 3.2, Dark);
                    block(x, y - 0.4, 2, 2.6, White);
                    block(x + 0.6 + side, y + 0.5 + pose.LookY, 0.8, 0.8, Dark);
                    break;
                case Mood.Adore:
                    // Big shiny puppy eyes.
                    block(x - 0.3 + side * 0.3, y - 0.9 + pose.LookY * 0.3, 2.6, 3.4, Dark);
                    block(x + 0.8 + side * 0.6, y - 0.6 + pose.LookY * 0.5, 1.2, 1.2, White);
                    block(x + side * 0.6, y + 1.2 + pose.LookY * 0.5, 0.8, 0.8, White);
                    block(x + 1.3 + side * 0.4, y + 1.5 + pose.LookY * 0.4, 0.5, 0.5, Pink);
                    break;
                case Mood.Stare:
                    block(x - 0.2, y + 0.3, 2.4, 0.5, Dark);
                    block(x + side * 0.3, y + 0.5, 2, 1.5, Dark);
                    block(x + 0.7 + side, y + 0.9, 0.7, 0.7, White);
                    break;
                case Mood.Angry:
                    block(x + side * 0.4, y - 0.1, 2, 2.3, Dark);
                    block(x + 0.8 + side, y + 0.4, 0.8, 0.8, White);
                    // Brows slope down toward the middle of the face.
                    for (var i = 0; i < 5; i++) block(x - 0.2 + i * 0.5, y - (x < look.Eyes.Average() ? 1.5 - i * 0.25 : 0.5 + i * 0.25), 0.6, 0.6, Dark);
                    break;
                case Mood.Dizzy:
                    for (var i = 0; i < 4; i++)
                    {
                        block(x + i * 0.5, y + i * 0.5, 0.6, 0.6, Dark);
                        block(x + i * 0.5, y + 1.5 - i * 0.5, 0.6, 0.6, Dark);
                    }
                    break;
                default:
                    double[] curve = pose.Mood == Mood.Happy ? [1.2, 0.7, 0.4, 0.7, 1.2] : [0.8, 1.2, 1.4, 1.2, 0.8];
                    for (var i = 0; i < 5; i++) block(x - 0.25 + i * 0.5, y + curve[i], 0.6, 0.7, Dark);
                    break;
            }
        }
        if (look.Mouth is not var (mx, my)) return;
        if (pose.Gasp) block(mx + 0.25, my, 1.5, 1.5, Dark);
        else for (var i = 0; i < 5; i++) block(mx - 0.25 + i * 0.5, my + i % 2 * 0.5, 0.5, 0.5, Dark);
    }

    static void DrawFx(DrawingContext dc, Pose pose)
    {
        void Shape(string[] rows, double x, double y, Brush brush, double size = Px)
        {
            for (var r = 0; r < rows.Length; r++)
                for (var c = 0; c < 3; c++)
                    if (rows[r][c] == 'K') dc.DrawRectangle(brush, null, new Rect(Math.Round(x + c * size), Math.Round(y + r * size), size, size));
        }
        if (pose.Rush && pose.Angle == 0)
            for (var i = 0; i < 4; i++) dc.DrawRectangle(White, null, new Rect(new[] { 45, 72, 142, 172 }[i], 88 + (pose.Flail + i) % 3 * Px, 3, 20));
        for (var i = 0; i < 3; i++)
        {
            var rise = (pose.Phase + i * 0.33) % 1;
            var x = i switch { 0 => 38.0, 1 => 168, _ => 48 + Math.Sin(rise * 9) * 4 };
            if (pose.Fx == Fx.Hearts) Shape(Heart, x, 150 - rise * 55 - i * 6, Pink, i == 2 ? 3 : Px);
            if (pose.Fx == Fx.Notes) Shape(Note, x + Math.Sin(rise * 8) * 6, 150 - rise * 55, i == 1 ? Pink : Lilac, 4);
            if (pose.Fx == Fx.Sparkles) Shape(Star, x + Math.Sin(rise * 6 + i) * 8, 146 - rise * 50 - i * 8, i == 1 ? Pink : Gold, 4 - i % 2);
            if (pose.Fx == Fx.Drops) Shape(Droplet, x + (i - 1) * rise * 10, 96 + rise * 70, Rain, 3);
            if (pose.Fx == Fx.Bubbles)
            {
                // Bubbles swell as they drift up and away from the mouth.
                var spot = new Point(W / 2 + (pose.Flip ? 1 : -1) * (30 + rise * 40) + Math.Sin(rise * 8 + i) * 6, 140 - rise * 60);
                dc.DrawEllipse(Film, Rainbow, spot, 4 + rise * 7, 4 + rise * 7);
                dc.DrawRectangle(White, null, new Rect(spot.X - 3 - rise * 2, spot.Y - 3 - rise * 2, 3, 3));
            }
            if (pose.Fx == Fx.Juggle)
            {
                var toss = (pose.Phase * 0.9 + i / 3.0) % 1;
                dc.DrawRectangle(i == 0 ? Pink : i == 1 ? Gold : Rain, null, new Rect(W / 2 - 52 + 104 * toss - 5, 128 - Math.Sin(toss * Math.PI) * 62, 10, 10));
            }
            if (pose.Fx == Fx.Umbrella)
            {
                for (var d = 0; d < 3; d++)
                {
                    // Drops over the umbrella stop there, the others reach the floor.
                    var fall = (pose.Phase * 1.3 + (i * 3 + d) * 0.29) % 1;
                    double dropX = 26 + (i * 3 + d) * 20, stop = Math.Abs(dropX - W / 2) < 56 ? 78 : H - 8;
                    dc.DrawRectangle(Rain, null, new Rect(dropX, 34 + fall * (stop - 34), 3, 8));
                }
                if (i < 2) continue;
                dc.DrawRectangle(Rim, null, new Rect(W / 2 + 38, 100, 4, 58));
                for (var r = 0; r < 4; r++) dc.DrawRectangle(r == 3 ? Rim : Dish, null, new Rect(W / 2 - 26 - r * 10, 78 + r * 6, 52 + r * 20, 6.3));
            }
            if (pose.Fx == Fx.Flower && i == 0)
            {
                double fx = W / 2 + (pose.Flip ? 54 : -54), fy = 128;
                dc.DrawRectangle(Stem, null, new Rect(fx - 2, fy, 4, 34));
                foreach (var (px, py) in new[] { (-8, 0), (8, 0), (0, -8), (0, 8) }) dc.DrawRectangle(Pink, null, new Rect(fx - 5 + px, fy - 5 + py, 10, 10));
                dc.DrawRectangle(Gold, null, new Rect(fx - 4, fy - 4, 8, 8));
            }
            if (pose.Fx == Fx.Balloon && i == 0)
            {
                dc.DrawRectangle(DustEdge, null, new Rect(W / 2 + 19, 58, 2, 62));
                dc.DrawEllipse(Dish, null, new Point(W / 2 + 20, 34), 22, 26);
                dc.DrawRectangle(Dish, null, new Rect(W / 2 + 16, 58, 8, 5));
                dc.DrawRectangle(White, null, new Rect(W / 2 + 7, 20, 6, 9));
            }
            if (pose.Fx == Fx.Butterfly && i == 0)
            {
                // It circles for a while, then lands on the critter's head.
                var near = Math.Clamp((pose.Phase - 0.35) / 0.25, 0, 1);
                double angle = pose.Phase * 12, bx = W / 2 + Math.Cos(angle) * 62 * (1 - near), by = 104 + Math.Sin(angle * 1.7) * 14 * (1 - near);
                var wing = 3 + 7 * Math.Abs(Math.Sin(pose.Phase * (near < 1 ? 70 : 18)));
                dc.DrawRectangle(Pink, null, new Rect(bx - 1.5 - wing, by - 7, wing, 8));
                dc.DrawRectangle(Pink, null, new Rect(bx + 1.5, by - 7, wing, 8));
                dc.DrawRectangle(Lilac, null, new Rect(bx - 1.5 - wing * 0.7, by + 1, wing * 0.7, 5));
                dc.DrawRectangle(Lilac, null, new Rect(bx + 1.5, by + 1, wing * 0.7, 5));
                dc.DrawRectangle(Dark, null, new Rect(bx - 1.5, by - 6, 3, 12));
            }
            if (pose.Fx is Fx.Flames or Fx.Ink)
            {
                // Breathed out to the side the critter faces.
                var away = 46 + rise * 40;
                Shape(pose.Fx == Fx.Flames ? Flame : Heart[1..].Append(".K.").ToArray(), pose.Flip ? W / 2 + away - 10 : W / 2 - away - 5, 150 - rise * 18 + (i - 1) * 7, pose.Fx == Fx.Ink ? InkBlot : i == 1 ? Gold : Fire, 3 + rise * 3);
            }
            if (pose.Fx != Fx.Stars) continue;
            var turn = pose.Phase * 9 + i * Math.Tau / 3;
            Shape(Star, 104 + Math.Cos(turn) * 48, 106 + Math.Sin(turn) * 7, Gold, 4);
        }
    }

    // A tumbling dust cloud. Each step shuffles the puffs the same way every time.
    static void DrawCloud(DrawingContext dc, Pose pose)
    {
        double Mix(double i) => Math.Abs(Math.Sin(i * 12.9 + pose.Phase * 78.2) * 43758.5) % 1;
        for (var layer = 0; layer < 2; layer++)
            for (var i = 0; i < 9; i++)
            {
                var turn = i * Math.Tau / 9;
                var size = 13 + Mix(i) * 9;
                var spot = new Point(W / 2 + Math.Cos(turn) * (38 + Mix(i + 20) * 14), H - 34 + Math.Sin(turn) * (20 + Mix(i + 40) * 8));
                dc.DrawEllipse(layer == 0 ? DustEdge : Dust, null, spot, layer == 0 ? size + 2 : size, layer == 0 ? size + 2 : size);
            }
        for (var i = 0; i < 3; i++)
        {
            double x = 40 + Mix(i + 60) * 130, y = H - 95 + Mix(i + 80) * 70, size = 4 + i % 2;
            dc.DrawRectangle(i == 1 ? Pink : Gold, null, new Rect(x - size * 1.5, y - size / 2, size * 3, size));
            dc.DrawRectangle(i == 1 ? Pink : Gold, null, new Rect(x - size / 2, y - size * 1.5, size, size * 3));
        }
    }

    // Bowl 1 is empty; 2 to 4 is how full it is.
    static void DrawBowl(DrawingContext dc, Pose pose)
    {
        const double left = 14, floor = H - 2;
        var snack = Paint(Trick.Of(pose.Name).Snack);
        for (var row = 0; row < pose.Bowl - 1; row++)
        {
            dc.DrawRectangle(Rim, null, new Rect(left + 7 + row * 5, floor - 21 - row * 5, 30 - row * 10, 6));
            dc.DrawRectangle(snack, null, new Rect(left + 9 + row * 5, floor - 19 - row * 5, 26 - row * 10, 5));
        }
        dc.DrawRectangle(Rim, null, new Rect(left, floor - 16, 44, 5));
        dc.DrawRectangle(Dish, null, new Rect(left + 3, floor - 11, 38, 6));
        dc.DrawRectangle(Rim, null, new Rect(left + 7, floor - 5, 30, 5));
        dc.DrawRectangle(White, null, new Rect(left + 19, floor - 10, 6, 4));
    }

    static void DrawBubble(DrawingContext dc, Pose pose)
    {
        var words = new FormattedText(pose.Text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, 13.5, Dark, 1.25) { MaxTextWidth = W - 34, MaxTextHeight = 76, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center };
        double wide = Math.Max(words.WidthIncludingTrailingWhitespace, 14) + 22, tall = words.Height + 12, bottom = 94;
        dc.PushTransform(new ScaleTransform(pose.Pop, pose.Pop, W / 2, bottom));
        var box = new RectangleGeometry(new Rect(W / 2 - wide / 2, bottom - tall, wide, tall), 11, 11);
        var tip = Geometry.Parse("M 103,92 L 110,101 L 117,92 Z");
        dc.DrawGeometry(White, Outline, Geometry.Combine(box, tip, GeometryCombineMode.Union, null));
        dc.DrawText(words, new Point(W / 2 - (W - 34) / 2, bottom - tall + 6));
        dc.Pop();
    }

    public static ImageSource Icon(Item item)
    {
        var picture = new DrawingGroup();
        RenderOptions.SetEdgeMode(picture, EdgeMode.Aliased);
        using (var dc = picture.Open())
        {
            dc.DrawRectangle(System.Windows.Media.Brushes.Transparent, null, new Rect(-8, -4, 16, 12));
            item.Draw((x, y, w, h, brush) => dc.DrawRectangle(brush, null, new Rect(x, y, w, h)), 0, 0);
        }
        return Frozen(new DrawingImage(picture));
    }

    public static ImageSource Icon(Critter look, string outfit = "")
    {
        var picture = new DrawingGroup();
        RenderOptions.SetEdgeMode(picture, EdgeMode.Aliased);
        using (var dc = picture.Open())
        {
            dc.DrawRectangle(System.Windows.Media.Brushes.Transparent, null, new Rect(0, 0, 20, 15));
            DrawCritter(dc, new Pose { Name = look.Name, Stride = -1, Outfit = outfit }, look with { Tail = false });
        }
        return Frozen(new DrawingImage(picture));
    }
}

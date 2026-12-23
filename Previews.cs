using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace DesktopCritters;

// Draws the README's animation frames with the pet's real code, without capturing the screen.
public static class Previews
{
    const int Fps = 15;
    static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(0x4a, 0x3f, 0x6b)), Paper = new SolidColorBrush(Color.FromRgb(0xff, 0xf6, 0xfb));

    static void Shoot(FrameworkElement scene, string path)
    {
        scene.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        scene.Arrange(new Rect(scene.DesiredSize));
        scene.UpdateLayout();
        var image = new RenderTargetBitmap((int)(scene.ActualWidth + scene.Margin.Left + scene.Margin.Right), (int)(scene.ActualHeight + scene.Margin.Top + scene.Margin.Bottom), 96, 96, PixelFormats.Pbgra32);
        image.Render(scene);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    static Pose Still(string name, double now) => new()
    {
        Name = name, Stride = -1, Wide = 1 - Math.Sin(now * 2.4) * 0.03, Tall = 1 + Math.Sin(now * 2.4) * 0.03, Glow = (int)(now * 1.8) % 2 == 0, Text = "", Pop = 1, Shadow = true,
    };

    static void Grid(string folder, string title, int columns, double height, int frames, (string Label, Func<double, int, Pose> Pose)[] cells)
    {
        var views = cells.Select(_ => new PetView()).ToArray();
        var sheet = new UniformGrid { Columns = columns, Background = Paper };
        for (var i = 0; i < cells.Length; i++)
        {
            var cell = new Canvas { Width = Pet.W, Height = height, ClipToBounds = true };
            Canvas.SetTop(views[i], height - 30 - Pet.H);
            var label = new TextBlock { Text = cells[i].Label, Width = Pet.W, TextAlignment = TextAlignment.Center, FontWeight = FontWeights.Bold, FontSize = 14, Foreground = Ink };
            Canvas.SetTop(label, height - 26);
            cell.Children.Add(views[i]);
            cell.Children.Add(label);
            sheet.Children.Add(cell);
        }
        for (var f = 0; f < frames; f++)
        {
            for (var i = 0; i < cells.Length; i++) views[i].Show(cells[i].Pose((double)f / Fps, f));
            Shoot(sheet, Path.Combine(folder, $"{title}_{f:000}.png"));
        }
    }

    static Pose Walk(string name, double now) => Still(name, now) with { Stride = (int)(now * 7) % 4, Lift = (int)(now * 7) % 2 * Pet.Px, Flip = true };

    public static void Save(string folder)
    {
        Directory.CreateDirectory(folder);
        Grid(folder, "critters", 6, 120, 45, Critter.All.Select((look, n) => (look.Name, new Func<double, int, Pose>((now, f) =>
            f >= 30 ? Walk(look.Name, now) : Still(look.Name, now) with { Mood = (f + n * 4) % 45 < 3 ? Mood.Closed : Mood.Open, LookX = Math.Sin(now * 3) * 0.5 }))).ToArray());
        Grid(folder, "tricks", 4, 200, 45,
        [
            ("eats", (now, _) => Still("Bun", now) with { Mood = Mood.Happy, Bowl = 4 - (int)Math.Min(3, now), Gasp = (int)(now * 7) % 2 == 0, Lean = -1.2 - Math.Sin(now * 22) * 0.6, Text = "nom nom nom" }),
            ("rolls", (now, _) => Still("Sprinkle", now) with { Angle = now * 240, Mood = Mood.Happy }),
            ("breathes fire", (now, _) => Still("Cinder", now) with { Mood = Mood.Happy, Gasp = true, Fx = Fx.Flames, Phase = now % 1, Text = "rawr!!" }),
            ("belly slides", (now, _) => Still("Waddle", now) with { Angle = -82, Mood = Mood.Happy }),
            ("blows bubbles", (now, _) => Still("Axie", now) with { Gasp = now % 1.2 < 0.6, Fx = Fx.Bubbles, Phase = now / 3 % 1 }),
            ("meets a butterfly", (now, _) => Still("Bao", now) with { Mood = Mood.Adore, LookY = -0.4, LookX = Math.Cos(now * 2.4) * 0.6, Fx = Fx.Butterfly, Phase = now / 3 }),
            ("begs", (now, _) => Still("Hamlet", now) with { Mood = Mood.Adore, Bowl = 1, Lift = Math.Abs(Math.Sin(now * 5)) * 5, Text = "truffles pls?" }),
            ("parties", (now, _) => Still("Flan", now) with { Mood = Mood.Happy, Fx = Fx.Notes, Phase = now / 3 % 1, Lean = Math.Sin(now * 7.85) * 2, Lift = Math.Abs(Math.Sin(now * 7.85)) * 14, Text = "PARTY!!!" }),
            ("juggles", (now, _) => Still("Moo", now) with { Mood = Mood.Happy, Fx = Fx.Juggle, Phase = now }),
            ("stays dry", (now, _) => Still("Koko", now) with { Mood = Mood.Happy, Fx = Fx.Umbrella, Phase = now }),
            ("is cool", (now, _) => Still("Nugget", now) with { Mood = Mood.Cool, Lean = 0.8, Text = "deal with it" }),
            ("brings a flower", (now, _) => Still("Baa", now) with { Mood = Mood.Adore, Fx = Fx.Flower, Lean = Math.Sin(now * 3) * 0.7, Text = "for u <3" }),
            ("walks", (now, _) => Walk("Nugget", now)),
            ("jumps", (now, _) => { var up = Math.Abs(Math.Sin(now * 7)); return Still("Lily", now) with { Mood = Mood.Happy, Fx = Fx.Hearts, Phase = now % 1, Lift = up * 25, Wide = 1.12 - 0.24 * up, Tall = 0.85 + 0.3 * up }; }),
            ("loves pets", (now, _) => Still("Rusty", now) with { Mood = Mood.Happy, Fx = Fx.Hearts, Phase = now / 1.5 % 1, Text = "prrrr" }),
            ("dances", (now, _) => Still("Avo", now) with { Mood = Mood.Happy, Fx = Fx.Notes, Phase = now / 3 % 1, Lean = Math.Sin(now * 9) * 1.6, Lift = Math.Abs(Math.Sin(now * 9)) * 6, Text = "♪" }),
            ("falls", (now, f) => Still("Bit", now) with { Mood = Mood.Scared, Gasp = true, Rush = true, Flail = f % 4, Wide = 0.9, Tall = 1.15, Text = "aaaaaaaa!", Shadow = false }),
            ("gets dizzy", (now, _) => Still("Orbit", now) with { Mood = Mood.Dizzy, Fx = Fx.Stars, Phase = now / 3 * Math.Tau / 9 * 4 }),
            ("yawns", (now, _) => { var up = Math.Max(0, Math.Sin(now * 2)); return Still("Mooni", now) with { Mood = Mood.Closed, Gasp = up > 0.35, Tall = 1 + 0.14 * up, Wide = 1 - 0.06 * up }; }),
            ("naps", (now, _) => Still("Truffle", now) with { Mood = Mood.Closed, Text = new string('z', 1 + (int)now % 3) }),
        ]);

        string[] models = ["Bun", "Rusty", "Lily", "Bao", "Waddle", "Boop", "Hamlet", "Hoot", "Sprinkle", "Bit", "Koko", "Truffle"];
        string[] outfits = ["Flowers", "Santa hat,Scarf", "Crown", "Party hat,Bow tie", "Top hat,Bow tie", "Halo", "Chef hat", "Wizard hat,Specs", "Beanie,Hearts", "Shades,Bell", "Big bow", "Specs"];
        Grid(folder, "wardrobe", 6, 150, 45, models.Select((name, n) => (outfits[n].Replace(",", " + ").ToLowerInvariant(), new Func<double, int, Pose>((now, f) =>
            Still(name, now) with { Outfit = outfits[n], Mood = (f + n * 4) % 45 < 3 ? Mood.Closed : Mood.Open, LookX = Math.Sin(now * 3) * 0.5 }))).ToArray());

        var yard = new Rect(0, 0, 900, 480);
        var stack = new[] { "Moo", "Bao", "Axie", "Koko", "Bun" }.Select((name, i) =>
        {
            var pet = new Pet((_, _) => yard, yard) { Name = name };
            pet.Start(20 + i * 160, yard.Bottom - Pet.H);
            pet.Step(0, 0, new(450, 100));
            return (Pet: pet, View: new PetView());
        }).ToList();
        var troupe = new Troupe(new Bonds([], () => { }));
        var field = new Canvas { Width = yard.Width, Height = yard.Height, Background = Paper, ClipToBounds = true };
        foreach (var one in stack) field.Children.Add(one.View);
        troupe.Start(Game.Tower, stack.Select(o => o.Pet), 0, true);
        for (var f = 0; f < 270 && (troupe.Active || f < 5); f++)
        {
            for (var i = 1; i <= 4; i++)
            {
                troupe.Step((f + i / 4.0) / Fps, stack.Select(o => o.Pet).ToList(), false);
                foreach (var one in stack) one.View.Show(one.Pet.Step((f + i / 4.0) / Fps, 0, new(450, 100)));
            }
            foreach (var one in stack) { Canvas.SetLeft(one.View, one.Pet.X); Canvas.SetTop(one.View, one.Pet.Y); }
            Shoot(field, Path.Combine(folder, $"tower_{f:000}.png"));
        }

        var room = new Rect(0, 0, 1000, 330);
        var actors = new[] { "Bao", "Rusty", "Bun", "Boop" }.Select((name, i) =>
        {
            var pet = new Pet((_, _) => room, room) { Name = name };
            pet.Start(60 + i * 220, room.Bottom - Pet.H);
            pet.Step(0, 0, new(500, 100));
            return (Pet: pet, View: new PetView());
        }).ToList();
        var studio = new Studio();
        var tv = new TvView();
        var set = new Canvas { Width = room.Width, Height = room.Height, Background = Paper, ClipToBounds = true };
        set.Children.Add(tv);
        foreach (var one in actors) set.Children.Add(one.View);
        studio.Start(Show.All[0], actors.Select(o => o.Pet), 0, true, false, 0);
        for (var f = 0; f < 1200 && (studio.Active || f < 5); f++)
        {
            for (var i = 1; i <= 4; i++)
            {
                studio.Step((f + i / 4.0) / Fps, actors.Select(o => o.Pet).ToList(), false, 0, false);
                foreach (var one in actors) one.View.Show(one.Pet.Step((f + i / 4.0) / Fps, 0, new(500, 100)));
            }
            foreach (var one in actors) { Canvas.SetLeft(one.View, one.Pet.X); Canvas.SetTop(one.View, one.Pet.Y); }
            tv.Visibility = studio.Screen == null ? Visibility.Hidden : Visibility.Visible;
            if (studio.Screen is { } live) { tv.Show(live); Canvas.SetLeft(tv, live.Spot.X); Canvas.SetTop(tv, live.Spot.Y); }
            Shoot(set, Path.Combine(folder, $"show_{f:0000}.png"));
        }

        var stage = new Rect(0, 0, 900, 360);
        var pet = new Pet((_, _) => stage, stage) { Name = "Boba" };
        pet.Start(0, stage.Bottom - Pet.H);
        var view = new PetView();
        var scene = new Canvas { Width = stage.Width, Height = stage.Height, Background = Paper, ClipToBounds = true };
        scene.Children.Add(view);
        for (var f = 0; f < 105; f++)
        {
            if (f == 8) pet.Press(new(0, 0));
            if (f == 11) pet.Release();
            for (var i = 1; i <= 4; i++)
            {
                if (f is >= 8 and < 11) pet.Drag(new(((f - 8) * 4 + i) * 26, ((f - 8) * 4 + i) * -20));
                view.Show(pet.Step((f + i / 4.0) / Fps, 0, new(700, 100)));
            }
            Canvas.SetLeft(view, pet.X);
            Canvas.SetTop(view, pet.Y);
            Shoot(scene, Path.Combine(folder, $"throw_{f:000}.png"));
        }

        var ring = new Rect(0, 0, 900, 230);
        foreach (var name in new[] { "fight", "talk" })
        {
            Pet[] pair = [new((_, _) => ring, ring) { Name = "Rusty" }, new((_, _) => ring, ring) { Name = "Lily" }];
            PetView[] faces = [new(), new()];
            var beef = new Beef(new Bonds(new() { ["Lily|Rusty"] = name == "talk" ? 60 : 0 }, () => { }));
            var arena = new Canvas { Width = ring.Width, Height = ring.Height, Background = Paper, ClipToBounds = true };
            for (var i = 0; i < 2; i++)
            {
                pair[i].Start(220 + i * 210, ring.Bottom - Pet.H);
                arena.Children.Add(faces[i]);
            }
            if (name == "talk") beef.StartChat(pair[0], pair[1], 0);
            else beef.Start(pair[0], pair[1], 0, true);
            for (var f = 0; f < 240 && (beef.Active || f < 5); f++)
            {
                for (var i = 1; i <= 4; i++)
                {
                    var now = (f + i / 4.0) / Fps;
                    beef.Step(now, pair, true);
                    for (var n = 0; n < 2; n++) faces[n].Show(pair[n].Step(now, 0, new(450, 100)));
                }
                for (var n = 0; n < 2; n++) { Canvas.SetLeft(faces[n], pair[n].X); Canvas.SetTop(faces[n], pair[n].Y); }
                Shoot(arena, Path.Combine(folder, $"{name}_{f:000}.png"));
            }
        }

        foreach (var dark in new[] { false, true })
        {
            Theme.Apply(dark);
            var settings = new Settings { Dark = dark };
            var chat = new ChatWindow(new Pet((_, _) => stage, stage), settings) { Left = -9999, ShowActivated = false };
            chat.Wear(new Pet((_, _) => stage, stage) { Name = "Rusty" }, PetView.Icon(Critter.All.First(c => c.Name == "Rusty")));
            chat.Demo();
            chat.Show();
            Dispatch(400);
            Shoot((FrameworkElement)chat.Content, Path.Combine(folder, dark ? "chat_dark.png" : "chat_light.png"));
            chat.Hide();
            var menu = new MenuWindow(settings) { Left = -9999, ShowActivated = false };
            menu.Fill(Critter.All.Select(c => (c.Name, PetView.Icon(c))), new[] { "Rusty", "Bun" }, false, "Rusty is besties with Bun  •  friends with Lily, Avo  •  enemies with Boop");
            menu.Show();
            Dispatch(100);
            Shoot((FrameworkElement)menu.Content, Path.Combine(folder, dark ? "menu_dark.png" : "menu_light.png"));
            if (dark)
            {
                var model = Critter.All.First(c => c.Name == "Bao");
                menu.Closet = () => ("Bao", Item.All.Select(i => (i.Name, PetView.Icon(model, i.Name), i.Name == "Crown")));
                menu.Dress.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Shoot((FrameworkElement)menu.Content, Path.Combine(folder, "menu_closet.png"));
                menu.Watch.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Shoot((FrameworkElement)menu.Content, Path.Combine(folder, "menu_guide.png"));
            }
            menu.Hide();
        }
    }

    static void Dispatch(int milliseconds)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }
}

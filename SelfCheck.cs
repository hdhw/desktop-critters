using System.Net.Http;

namespace DesktopCritters;

public static class SelfCheck
{
    static void Must(bool fine, string what) { if (!fine) throw new InvalidOperationException("Failed: " + what); }

    public static int Run()
    {
        try
        {
            Sprites();
            Words();
            Moves();
            Fights();
            Games();
            Shows();
            Cut();
            Task.Run(Online).GetAwaiter().GetResult();
            Console.Out.WriteLine("All checks passed");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    static void Sprites()
    {
        Must(Critter.All.Select(c => c.Name).Distinct().Count() == Critter.All.Length, "names are unique");
        foreach (var look in Critter.All)
        {
            Must(look.Sprite.Length == 15 && look.Sprite.All(r => r.Length == 20), look.Name + " is 20x15");
            Must(look.Sprite.SelectMany(r => r).All(k => k is '.' or 'M' || look.Colors.ContainsKey(k)), look.Name + " has all its colors");
            Must(!look.Sprite.Any(r => r.Contains('A')) || look.Colors.ContainsKey('B'), look.Name + " has a glow color");
            Must(Trick.Has(look.Name), look.Name + " has a trick");
            Must(look.Eyes.Count() == 2, look.Name + " has two eyes");
        }
    }

    static void Words()
    {
        Must(Fo.SplitCommand("ok!\n```powershell\nGet-Date\n```") == ("ok!", "Get-Date"), "one command is found");
        Must(Fo.SplitCommand("just chatting") == ("just chatting", null), "chat has no command");
        Must(Fo.SplitCommand("```powershell\na\n```\n```powershell\nb\n```").Command == null, "two commands are refused");
        Must(Fo.Parse("event: message\ndata: {\"result\":{\"structuredContent\":{\"status\":\"complete\"}}}").GetProperty("status").GetString() == "complete", "answers are read");
        Must(Quick.Parse("Open Calculator!") == ("app", "Calculator"), "open an app");
        Must(Quick.Parse("Head to, google.com") == ("site", "https://google.com"), "open a site");
        Must(Quick.Parse("open my downloads folder please") == ("folder", "downloads"), "open a folder");
        Must(Quick.Parse("open evil.exe") == ("app", "evil.exe"), "files aren't sites");
        Must(Quick.Parse("head to file:///C:/x") == null && Quick.Parse("how do i open a jar") == null, "other text is left alone");
        Quick.App[] apps = [new("Uninstall Steam", "1"), new("Steam Support", "2"), new("Steam", "3")];
        Must(Quick.Pick(apps, "steam")?.AppID == "3" && Quick.Pick(apps[..1], "steam") == null, "the right app is picked");
        Must(Peek.Tidy("SKIP") == "" && Peek.Tidy("\n\"browsing da web hmmm\"\nmore") == "browsing da web hmmm", "teases are tidied");
    }

    static void Moves()
    {
        var screen = new Rect(0, 0, 1600, 900);
        var cursor = new Point(500, 500);
        double now = 0, idle = 0;
        var pet = new Pet((_, _) => screen, screen);
        pet.Start(1000, 900 - Pet.H);
        void Pass(double seconds) { for (var end = now + seconds; now < end;) pet.Step(now += 0.016, idle, cursor); }
        void Settle() { for (var end = now + 12; pet.Falling && now < end;) Pass(0.016); Must(!pet.Falling && pet.Y == 900 - Pet.H, "it lands on the floor"); }

        Pass(1);
        pet.Press(new(0, 0));
        for (var i = 1; i <= 8; i++) { pet.Drag(new(i * 60, i * -30)); Pass(0.016); }
        pet.Release();
        double low = pet.X, high = pet.X;
        while (pet.Falling && now < 30) { Pass(0.016); (low, high) = (Math.Min(low, pet.X), Math.Max(high, pet.X)); }
        Must(high > 1430 && pet.X < high - 50, "a throw bounces off the wall");
        Settle();
        Must(pet.GettingUp, "a thrown critter stays down first");
        var flat = 0.0; var last = 90.0; var jump = 0.0; var rest = pet.X;
        while (pet.GettingUp && now < 60)
        {
            var angle = pet.Step(now += 0.016, idle, cursor).Angle;
            if (last != 90) jump = Math.Max(jump, Math.Abs(angle - last));
            (flat, last) = (Math.Max(flat, Math.Abs(angle)), angle);
        }
        Must(flat > 80 && jump < 45 && Math.Abs(last) < 5 && pet.X == rest, "it gets up smoothly, right where it fell");
        for (var i = 1; i <= 8; i++) { if (i == 1) pet.Press(new(0, 0)); pet.Drag(new(i * -60, i * -30)); Pass(0.016); }
        pet.Release(); Settle(); Pass(0.5);
        pet.Press(new(0, 0)); Pass(0.1);
        Must(!pet.GettingUp, "grabbing it works while it's down");
        pet.Release(); Pass(3);

        pet.Press(new(0, 0)); pet.Drag(new(0, -400)); Pass(0.3); pet.Release(); Pass(0.1);
        Must(pet.Falling, "a drop falls");
        var x = pet.X;
        pet.Press(new(0, 0)); Pass(0.2);
        Must(!pet.Falling && pet.Y < 700, "it can be caught");
        pet.Release(); Settle();
        Must(pet.X == x, "a plain drop goes straight down");

        idle = 90; Pass(8);
        Must(pet.Roaming && pet.X != x, "it roams while you're away");
        idle = 0; Pass(0.2);
        Must(pet.Scared, "it panics when you return");
        var nearest = double.MaxValue;
        for (var i = 0; i < 120; i++) { Pass(0.016); nearest = Math.Min(nearest, (cursor - new Point(pet.X + Pet.W / 2, pet.Y + Pet.H - 7 * Pet.Px)).Length); }
        Must(nearest < 60, "it jumps at the cursor");
        Settle();
        idle = 700; Pass(1); idle = 0; Pass(1);
        Must(!pet.Scared && !pet.Falling, "it wakes calmly from a nap");

        pet.AskForFood(); Pass(1);
        Must(pet.Asking, "it asks for food");
        pet.Press(new(0, 0)); Pass(0.1); pet.Release(); Pass(0.1);
        Must(pet.Eating, "a click feeds it");
        Pass(4);
        Must(!pet.Eating && !pet.Asking, "it finishes eating");
        pet.AskForFood(); Pass(26);
        Must(!pet.Asking && !pet.Eating, "ignoring it is fine");
        pet.DropIn("hi"); Pass(0.1);
        Must(pet.Falling && pet.Y < 200, "it drops in from the top");
        for (var end = now + 12; pet.Falling && now < end;) Pass(0.016);
        Must(!pet.GettingUp && pet.Saying == "hi", "it lands on its feet and says hi");
        pet.Party(); Pass(1);
        Must(pet.Partying && !pet.Free, "it parties");
        Pass(6);
        Must(!pet.Partying, "parties end");
        foreach (var name in Critter.All.Select(c => c.Name).Append("My picture"))
        {
            pet.Name = name;
            pet.DoTrick();
            var from = pet.X;
            for (var end = now + 5; pet.Traveling && now < end;) Pass(0.016);
            Must(!pet.Traveling && pet.Y == 900 - Pet.H && pet.X >= 0 && pet.X <= 1600 - Pet.W, name + " finishes its trick on screen");
            Must(pet.X != from || !Trick.Of(name).Travels, name + " goes somewhere");
        }
    }

    static void Games()
    {
        var screen = new Rect(0, 0, 1600, 900);
        double now = 0, floor = 900 - Pet.H, highest = 900;
        var pets = new[] { "Bao", "Moo", "Axie", "Koko", "Baa", "Flan" }.Select((name, i) =>
        {
            var pet = new Pet((_, _) => screen, screen) { Name = name };
            pet.Start(i * 200, floor);
            return pet;
        }).ToList();
        var troupe = new Troupe(new Bonds([], () => { }));
        void Pass(double seconds)
        {
            for (var end = now + seconds; now < end;)
            {
                troupe.Step(now += 0.016, pets, false);
                foreach (var pet in pets) pet.Step(now, 0, new(0, 0));
                highest = Math.Min(highest, pets.Min(p => p.Y));
            }
        }
        void Settle(string what)
        {
            for (var end = now + 70; (troupe.Active || pets.Any(p => p.Falling || p.GettingUp || p.Y != floor)) && now < end;) Pass(0.1);
            Must(!troupe.Active && pets.All(p => p.Role == Role.None && p.Y == floor && p.X >= -60 && p.X <= 1440), what + ": " + string.Join(" ", pets.Select(p => $"{p.Role}@{p.X:0},{p.Y - floor:0}")));
        }
        void Begin(Game game) { for (var end = now + 60; !troupe.Start(game, pets, now, true) && now < end;) Pass(0.1); Must(troupe.Active, game + " starts"); }

        Pass(0.1);
        Begin(Game.Tower); Settle("a tower ends with everyone on the floor");
        Must(highest <= floor - 4 * 12 * Pet.Px, "five critters stack up");
        Begin(Game.Tower);
        for (var end = now + 60; !troupe.Climbed && now < end;) Pass(0.1);
        var top = pets.MinBy(p => p.Y)!;
        top.Press(new(0, 0)); Pass(0.1);
        Must(!troupe.Active, "grabbing one ends the tower");
        top.Release(); Settle("everyone falls down safely");
        Begin(Game.Parade); Settle("a parade ends");
        Must(pets.Max(p => p.X) > 1300, "a parade crosses the screen");
        Begin(Game.Tag); Settle("tag ends");

        var solo = pets[0];
        for (var i = 0; i < 40; i++)
        {
            for (var end = now + 60; !(solo.Available && solo.Free) && now < end;) Pass(0.1);
            solo.ShowAll(i); Pass(6.5);
            for (var end = now + 20; (solo.Falling || solo.GettingUp || solo.Y != floor) && now < end;) Pass(0.1);
            Must(solo.Y == floor && solo.X >= 0 && solo.X <= 1380, "quirk " + i + " ends on the floor");
        }

        var outfit = Item.Change("Santa hat,Scarf", Item.All.First(i => i.Name == "Crown"), true);
        Must(Item.Worn(outfit).Select(i => i.Name).Order().SequenceEqual(["Crown", "Scarf"]), "a new hat replaces the old one");
        Must(Item.Change(outfit, Item.All.First(i => i.Name == "Scarf"), false) == "Crown", "things come off");
    }

    static void Shows()
    {
        Must(Show.All.Select(s => s.Name).Distinct().Count() == Show.All.Length, "shows have their own names");
        foreach (var show in Show.All)
        {
            Must(show.Icon.Length == 5 && show.Icon.All(r => r.Length == 5), show.Name + " has a 5x5 icon");
            Must(show.Costumes.All(c => Item.Worn(c).Count() == c.Split(',', StringSplitOptions.RemoveEmptyEntries).Length), show.Name + " has real costumes");
            foreach (var script in show.Episodes) Must(Writers.Problem(show, script) == null, $"{show.Name}: {Writers.Problem(show, script)}");
        }

        var screen = new Rect(0, 0, 1600, 900);
        double now = 0, floor = 900 - Pet.H, longest = 0;
        var heard = new List<string>();
        var brawled = false;
        var everyone = new[] { "Bao", "Moo", "Bun", "Donut", "Baa", "Flan", "Koko" }.Select((name, i) =>
        {
            var pet = new Pet((_, _) => screen, screen) { Name = Critter.All.Any(c => c.Name == name) ? name : "Sprinkle", Outfit = "Halo" };
            pet.Start(i * 200, floor);
            pet.Noise += (_, words) => heard.Add(words);
            return pet;
        }).ToList();
        var pets = everyone;
        var studio = new Studio();
        void Pass(double seconds)
        {
            for (var end = now + seconds; now < end;)
            {
                studio.Step(now += 0.016, pets, false, 0, true);
                foreach (var pet in pets) pet.Step(now, 0, new(0, 0));
                brawled |= pets.Any(p => p.Role == Role.Brawl);
            }
        }
        void Begin(Show? show, int episode, bool nice)
        {
            for (var end = now + 90; !(pets.All(p => p.Available && p.Y == floor) && studio.Start(show, pets, now, true, nice, episode)) && now < end;) Pass(0.1);
            Must(studio.Active, (show?.Name ?? "a random show") + " starts");
        }
        void Wrap(string what)
        {
            var from = now;
            for (var broken = false; studio.Active; broken |= studio.Screen is { Broken: true })
            {
                Must(!broken && now - from < 150, what + " plays to the end");
                Pass(0.1);
            }
            longest = Math.Max(longest, now - from);
            Must(studio.Screen == null && pets.All(p => p.Role == Role.None && p.Costume == null && p.Outfit == "Halo" && p.Y == floor && p.X >= -60 && p.X <= 1440), what + " puts everyone back");
        }
        foreach (var show in Show.All)
            for (var episode = 0; episode < show.Episodes.Length; episode++)
            {
                pets = episode == 0 ? everyone : everyone.Take(show.Cast).ToList();
                Begin(show, episode, false);
                Wrap($"{show.Name} {episode + 1}");
            }
        Must(brawled, "shows have fights");
        Must(!heard.Any(l => l.IndexOfAny(['{', '[', '|']) >= 0), "every blank is filled in");
        brawled = false;
        Begin(Show.All.First(s => s.Name == "Wrestling"), 0, true); Wrap("nice wrestling");
        Must(!brawled, "play nice turns fights into dancing");

        pets = everyone.Take(2).ToList();
        Must(!studio.Start(Show.All.First(s => s.Cast == 3), pets, now, true, false), "a show needs its whole cast");
        Begin(null, -1, false); Pass(8);
        pets[0].Press(new(0, 0)); Pass(0.1);
        Must(studio.Screen is { Broken: true } && pets[1].Role == Role.None && pets[1].Costume == null, "grabbing an actor stops the show");
        pets[0].Release(); Pass(4);
        Must(!studio.Active, "the TV goes away");
        Must(longest < 100, "episodes are short");

        const string good = "a: hi {B}\nb near: [ok|no]\ncrowd laugh\na+b fight\n*: wow\na: bye";
        var written = Writers.Read($"sure!\n```\n=== cooking\r\n{good}\n```\n=== Nope\n{good}\n=== News ===\n{good}");
        Must(written.Select(e => e.Show.Name).SequenceEqual(["Cooking", "News"]), "Fo's episodes are read");
        foreach (var bad in new[] { "c: hi", "a explode", "a fight", "a+a love", "a+b+c hop", "a: {", "a: [x", "a: x]", "a: {c}", "a: [a|[b|c]]", "a", "*", "crowd dance", "A: hi", "a: " + new string('x', 76) })
            Must(Writers.Read($"=== Cooking\n{good}\n{bad}").Count == 0, $"\"{bad}\" never airs");
        Must(Writers.Read("").Count == 0 && Writers.Read("===").Count == 0 && Writers.Read("=== Cooking").Count == 0, "an empty reply is ignored");

        everyone[0].Name = "cat[1";
        studio.Fresh.AddRange(written);
        heard.Clear();
        Begin(Show.All.First(s => s.Name == "News"), -1, false); Wrap("a new episode");
        Must(studio.Fresh.Count == 1 && heard.Any(l => l is "ok" or "no"), "a new episode airs once");
        Begin(null, -1, false); Pass(6);
        studio.End(now); Pass(3);
        Must(!studio.Active && pets.All(p => p.Role == Role.None && p.Costume == null && p.Y == floor), "the TV can be turned off");

        pets = everyone.Take(2).ToList();
        Begin(Show.All[0], 0, false); Pass(6);
        everyone[2].PutAt(studio.Screen!.Value.Spot.X + 290);
        pets = everyone.Take(3).ToList();
        for (var end = now + 25; everyone[2].Role != Role.Star && now < end;) Pass(0.1);
        for (var end = now + 10; !everyone[2].Arrived && now < end;) Pass(0.1);
        var tv = studio.Screen!.Value.Spot;
        Must(everyone[2].X + Pet.W / 2 < tv.Left || everyone[2].X + Pet.W / 2 > tv.Right, "a latecomer sits outside the TV");
        Wrap("a show with a latecomer");
    }

    static void Fights()
    {
        var screen = new Rect(0, 0, 1600, 900);
        double now = 0, floor = 900 - Pet.H;
        Pet a = new((_, _) => screen, screen) { Name = "Rusty" }, b = new((_, _) => screen, screen) { Name = "Bun" };
        a.Start(200, floor); b.Start(1000, floor);
        Pet[] pets = [a, b];
        var scores = new Dictionary<string, int>();
        var bonds = new Bonds(scores, () => { });
        var beef = new Beef(bonds);
        bool brawled = false, close = false, nice = true;
        void Pass(double seconds)
        {
            for (var end = now + seconds; now < end;)
            {
                now += 0.016;
                beef.Step(now, pets, nice);
                foreach (var pet in pets) pet.Step(now, 0, new(0, 0));
                brawled |= beef.Brawling;
                close |= beef.Brawling && Math.Abs(a.X - b.X) < 80;
            }
        }
        void Finish(string what) { for (var end = now + 60; beef.Active && now < end;) Pass(0.1); Must(!beef.Active && pets.All(p => p.Role == Role.None && p.Y == floor && p.X >= -60 && p.X <= 1440), what); }

        var reply = "sure! [{\"a\":\"rusty\",\"b\":\"Bun\",\"feeling\":99,\"lines\":[\"so many tabs\",\"so many\"]},{\"a\":\"Rusty\",\"b\":\"Nobody\",\"feeling\":1,\"lines\":[\"a\",\"b\"]},{\"a\":\"Bun\",\"b\":\"Rusty\",\"lines\":[null]}]";
        var topics = Peek.ReadBanter(reply, ["Rusty", "Bun"]);
        Must(topics.Count == 1 && topics[0].A == "Rusty" && topics[0].Chat.Feeling == 6, "only good chats from Fo are kept");
        Must(Peek.ReadBanter(reply + "] hope [that] helps", ["Rusty", "Bun"]).Count == 1, "a stray bracket is fine");
        Must(Peek.ReadBanter("no ] idea [", ["Rusty"]).Count == 0 && Peek.ReadBanter("[oops]", ["Rusty"]).Count == 0, "a broken reply is ignored");
        var heard = new List<string>();
        foreach (var pet in pets) pet.Noise += (_, words) => heard.Add(words);
        scores["Bun|Rusty"] = 100;
        beef.Hear(topics, 0);
        for (var end = now + 400; !heard.Contains("so many") && now < end;) Pass(0.1);
        Must(heard.Contains("so many tabs") && heard.Contains("so many"), "critters say what Fo wrote");
        Finish("a chat from Fo ends");
        foreach (var sound in Enum.GetValues<Sound>())
        {
            var wave = Sfx.Wave(sound, "Bun", "hello there");
            var loudest = Enumerable.Range(22, wave.Length / 2 - 22).Max(i => Math.Abs((int)BitConverter.ToInt16(wave, i * 2)));
            Must(wave.Length > 1000 && (wave.Length < 44100 || sound == Sound.Song || sound >= Sound.Laugh && wave.Length < 90000) && loudest is > 1000 and < 12000, sound + " can be heard but isn't loud");
        }
        brawled = close = false;
        foreach (var (tier, chats) in Chat.All)
            foreach (var line in chats.SelectMany(c => c.Lines)) Must(line.Length <= 24, $"\"{line}\" fits a bubble");
        scores["Bun|Rusty"] = 0;
        beef.Start(a, b, now, true); Finish("a fight ends with both on the floor");
        Must(brawled && close, "they really fight");
        Must(scores["Bun|Rusty"] == -8, "a fight hurts, sorry helps a little");
        Must(Math.Abs(a.X - b.X) > 80, "a fight knocks them apart");
        brawled = false;
        beef.Start(b, a, now, false); Finish("a weird look can end nicely");
        Must(!brawled, "making peace has no brawl");
        foreach (var (score, tier) in new[] { (-80, Tier.Enemies), (-30, Tier.Rivals), (0, Tier.Frenemies), (30, Tier.Friends), (80, Tier.Besties) })
        {
            scores["Bun|Rusty"] = score;
            Must(bonds.Of("Rusty", "Bun") == tier && bonds.Of("Bun", "Rusty") == tier, tier + " both ways");
            beef.StartChat(a, b, now); Finish(tier + " finish their chat");
            Must(scores["Bun|Rusty"] != score && !brawled, "a chat changes how they feel");
        }
        scores["Bun|Rusty"] = 47;
        Must(bonds.Change("Rusty", "Bun", 5) == Tier.Besties && bonds.Summary("Bun", ["Bun", "Rusty"]) == "Bun is besties with Rusty", "a new status shows up");
        nice = false;
        beef.StartChat(a, b, now); Pass(0.1);
        Must(beef.Active, "play nice still lets them chat");
        Finish("a chat ends with play nice on");
        nice = true;
        beef.Start(a, b, now, true);
        for (var end = now + 60; !beef.Brawling && now < end;) Pass(0.1);
        a.Press(new(0, 0)); Pass(0.1);
        Must(!beef.Active && b.Role == Role.None, "picking one up breaks up the fight");
        a.Release(); Pass(3);
        beef.Start(a, b, now, true); Pass(0.1); nice = false; Pass(0.1);
        Must(!beef.Active, "play nice stops it");
        nice = true;
        for (var end = now + 400; !beef.Active && now < end;) Pass(0.1);
        Must(beef.Active, "they meet on their own");
    }

    static void Cut()
    {
        var folder = Directory.CreateTempSubdirectory("critter");
        try
        {
            var pixels = Enumerable.Repeat((byte)255, 32 * 32 * 4).ToArray();
            for (var y = 5; y < 15; y++) for (var i = 8; i < 20; i++) pixels[(y * 32 + i) * 4] = pixels[(y * 32 + i) * 4 + 1] = 0;
            string source = Path.Combine(folder.FullName, "in.png"), target = Path.Combine(folder.FullName, "out.png");
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(32, 32, 96, 96, PixelFormats.Bgra32, null, pixels, 128)));
            using (var file = File.Create(source)) encoder.Save(file);
            Cutout.Save(source, target);
            using var result = File.OpenRead(target);
            var image = BitmapFrame.Create(result, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            Must(image.PixelWidth == 12 && image.PixelHeight == 10, "the background is cut and cropped");
        }
        finally { folder.Delete(true); }
    }

    static async Task Online()
    {
        Must((await Shell.Run("if ($true) {\n  'h\u00e9llo'\n}")).Contains("h\u00e9llo"), "PowerShell runs");
        using var http = new HttpClient();
        using var server = new PhotoServer([1, 2, 3]);
        var address = $"http://127.0.0.1:{server.Port}";
        Must((await http.GetByteArrayAsync(address + server.Path)).Length == 3, "the secret link serves the image");
        Must((int)(await http.GetAsync(address + "/other.jpg")).StatusCode == 404, "other paths get nothing");
        server.Dispose();
        try { await http.GetAsync(address + server.Path); }
        catch (HttpRequestException) { return; }
        Must(false, "the link dies when closed");
    }
}

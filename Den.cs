using System.Diagnostics;
using System.Windows.Threading;

namespace DesktopCritters;

// Home of every critter on screen, plus the one menu, chat, and clock they share.
public sealed class Den
{
    const int Room = 12;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new(DispatcherPriority.Render);
    readonly Dictionary<string, BitmapSource> pictures = [];
    readonly List<PetWindow> windows = [];
    readonly Bonds bonds;
    readonly Beef beef;
    readonly Troupe troupe;
    readonly Studio studio = new();
    readonly TvWindow tv = new();
    readonly Settings settings;
    readonly MenuWindow menu;
    readonly ChatWindow chat;
    Pet clicked;
    bool quiet;
    // The last group activity asked for, waiting for whatever is going on to finish.
    Func<List<Pet>, double, bool>? wanted;
    double wantedUntil;
    // Infinite TV: the next show starts as soon as everyone is free again.
    bool endless, writing;
    Show? favorite;
    string gossip = "";

    public Den(Settings settings)
    {
        this.settings = settings;
        bonds = new Bonds(settings.Bonds, settings.Save);
        beef = new Beef(bonds);
        troupe = new Troupe(bonds);
        FindPictures();
        var names = settings.Critters.Where(Exists).Distinct().Take(Room).ToList();
        if (names.Count == 0) names.Add(pictures.Keys.LastOrDefault() ?? Critter.All[0].Name);
        foreach (var name in names) Add(name);
        clicked = windows[0].Pet;
        foreach (var window in windows) window.Pet.DropIn(window.Pet == clicked ? $"hi {Environment.UserName.ToLowerInvariant()} :3" : "hiii");

        chat = new ChatWindow(clicked, settings);
        menu = new MenuWindow(settings) { Picked = Pick, Closet = Closet, Wore = Wear, OnAir = () => endless || studio.Active };
        menu.AskFo += () => OpenChat(clicked);
        menu.Fed += () => clicked.Feed();
        menu.Surprised += Surprise;
        menu.Partied += () => Ask((pets, _) => Beef.Party(pets, true));
        menu.Performed += () => { if (!clicked.Perform()) clicked.Say("in a sec!"); };
        menu.Played += game =>
        {
            if (windows.Count < 2) clicked.Say("i need a friend\nfor that!");
            else Ask((pets, now) => troupe.Start(game, pets, now, true));
        };
        menu.Watched += show =>
        {
            var needed = show?.Cast ?? 2;
            if (windows.Count < needed) clicked.Say($"we need {needed} critters\nfor that show!");
            else
            {
                endless = show == DesktopCritters.Show.Infinite;
                favorite = endless ? null : show;
                Air(favorite);
            }
        };
        menu.SwitchedOff += () =>
        {
            (endless, wanted) = (false, null);
            if (studio.Active) studio.End(clock.Elapsed.TotalSeconds);
        };
        menu.Hushed += on => { quiet = on; foreach (var window in windows) window.Pet.Quiet = on; };
        menu.Added += name => { FindPictures(); Pick(name, true); };

        timer.Tick += (_, _) => Tick();
        timer.Start();
        Tick();
    }

    bool Exists(string name) => pictures.ContainsKey(name) || Critter.All.Any(c => c.Name == name);

    void Add(string name)
    {
        var pet = new Pet(Native.WorkArea, new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight)) { Name = name, Quiet = quiet, Outfit = Outfit(name) };
        var area = SystemParameters.WorkArea;
        // Takes the free spot nearest the corner, so newcomers don't stand on someone.
        var spots = Enumerable.Range(0, Room).Select(i => area.Right - Pet.W - i * 24 * Pet.Px).Where(x => x >= area.Left).DefaultIfEmpty(area.Left);
        var spot = spots.FirstOrDefault(x => windows.All(w => Math.Abs(w.Pet.X - x) > 18 * Pet.Px), area.Left);
        pet.Start(spot, area.Bottom - Pet.H, clock.Elapsed.TotalSeconds);
        pet.WantsToPeek += () => PeekNow(pet);
        pet.Flopped += () => Gasp(pet);
        pet.Noise += (sound, words) => { if (settings.Sounds) Sfx.Play(sound, pet.Name, words); };
        var window = new PetWindow(pet, this);
        windows.Add(window);
        window.Show();
    }

    // Brings a critter out or sends it home, and answers whether it is on screen now.
    bool Pick(string name, bool on)
    {
        var window = windows.Find(w => w.Pet.Name == name);
        if (on == (window != null)) return on;
        if (on)
        {
            if (windows.Count == Room)
            {
                clicked.Say("no room!! send\nsomeone home first");
                return false;
            }
            Add(name);
            windows[^1].Pet.DropIn($"{name.ToLowerInvariant()} reporting in :3");
        }
        else
        {
            if (windows.Count == 1)
            {
                clicked.Say("don't leave the\nscreen empty :(");
                return true;
            }
            windows.Remove(window!);
            window!.Close();
            if (clicked == window.Pet) clicked = windows[0].Pet;
        }
        settings.Critters = windows.Select(w => w.Pet.Name).ToList();
        settings.Save();
        return on;
    }

    // In December everyone starts out in a Santa hat, until they're dressed in something else.
    string Outfit(string name) => settings.Outfits.TryGetValue(name, out var outfit) ? outfit : DateTime.Today.Month == 12 ? "Santa hat" : "";

    (string, IEnumerable<(string, ImageSource, bool)>) Closet()
    {
        var look = Critter.All.FirstOrDefault(c => c.Name == clicked.Name);
        var worn = Item.Worn(clicked.Outfit).ToHashSet();
        return (clicked.Name, Item.All.Where(i => look != null || i.Slot == Slot.Head).Select(i => (i.Name, look != null ? PetView.Icon(look, i.Name) : PetView.Icon(i), worn.Contains(i))));
    }

    void Wear(string item, bool on)
    {
        clicked.Outfit = settings.Outfits[clicked.Name] = Item.Change(clicked.Outfit, Item.All.First(i => i.Name == item), on);
        settings.Save();
        if (on && clicked.Available) clicked.Say("how do i look??", 3, Sound.Twinkle);
    }

    void Ask(Func<List<Pet>, double, bool> activity)
    {
        (wanted, wantedUntil) = (activity, clock.Elapsed.TotalSeconds + 60);
        if (beef.Active || troupe.Active || studio.Active) clicked.Say("in a sec!");
    }

    void Air(Show? show) => Ask((pets, now) => studio.Start(show, pets, now, true, settings.PlayNice));

    // Keeps new episodes coming while people watch. With peeking off, nothing goes to Fo and the TV shows reruns.
    async void WriteMore()
    {
        if (writing || !settings.Peek || !Fo.HasKey || windows.Count < 2) return;
        if (studio.Fresh.Count > 1 && (favorite == null || studio.Fresh.Any(f => f.Show == favorite))) return;
        writing = true;
        try
        {
            var shows = DesktopCritters.Show.All.Where(s => s.Cast <= windows.Count).OrderBy(s => s == favorite ? -1 : Random.Shared.NextDouble()).Take(4).ToList();
            var fresh = await Writers.Write(shows, gossip);
            if (settings.Peek) studio.Fresh.AddRange(fresh);
        }
        catch (Exception) { }
        finally { writing = false; }
    }

    void Surprise()
    {
        var home = Critter.All.Select(c => c.Name).Concat(pictures.Keys).Where(name => windows.All(w => w.Pet.Name != name)).ToList();
        if (home.Count > 0) Pick(home[Random.Shared.Next(home.Count)], true);
    }

    public void Tick()
    {
        double now = clock.Elapsed.TotalSeconds, idle = Native.IdleSeconds;
        var cursor = Native.Cursor;
        var pets = windows.Select(w => w.Pet).ToList();
        if (wanted != null && now > wantedUntil) (wanted, endless) = (null, false);
        var watching = studio.Active;
        if (endless && wanted == null && !studio.Active && !beef.Active && !troupe.Active)
        {
            // Nobody touched the PC for 20 minutes, so stop asking Fo for more.
            if (idle > 1200)
            {
                endless = false;
                clicked.Say("r u still\nwatching??");
            }
            else Air(null);
        }
        // Waits for landings and wobbles too, so nobody is left out.
        if (wanted != null && !beef.Active && !troupe.Active && !studio.Active && !pets.Any(p => p.Falling || p.GettingUp || p.Partying) && wanted(pets, now)) wanted = null;
        if (!troupe.Active && !studio.Active && (wanted == null || beef.Active)) beef.Step(now, pets, !settings.PlayNice);
        troupe.Step(now, pets, beef.Active || studio.Active);
        studio.Step(now, pets, beef.Active || troupe.Active || wanted != null, idle, settings.PlayNice);
        if (studio.Active && !watching) WriteMore();
        if (tv.Show(studio.Screen)) foreach (var window in windows) window.Raise();
        foreach (var window in windows) window.Show(window.Pet.Step(now, idle, cursor), pictures.GetValueOrDefault(window.Pet.Name));
        timer.Interval = TimeSpan.FromMilliseconds(Math.Min(studio.Active ? 33 : 100, windows.Min(w => w.Pet.Delay)));
    }

    // Any PNG in the skins folder becomes a critter named after its file.
    void FindPictures()
    {
        pictures.Clear();
        if (!Directory.Exists(Settings.Skins)) return;
        foreach (var path in Directory.GetFiles(Settings.Skins, "*.png").Order())
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (Critter.All.Any(c => c.Name == name)) continue;
            try
            {
                using var file = File.OpenRead(path);
                pictures[name] = BitmapFrame.Create(file, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
            catch (Exception error) when (error is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException) { }
        }
    }

    // One critter close enough to see the crash has something to say about it.
    void Gasp(Pet thrown)
    {
        var witness = windows.Select(w => w.Pet).Where(p => p != thrown && p.Free).OrderBy(p => Math.Abs(p.X - thrown.X)).FirstOrDefault();
        if (witness == null || beef.Active) return;
        var tier = bonds.Of(witness.Name, thrown.Name);
        string[] lines = tier switch
        {
            Tier.Enemies or Tier.Rivals => ["LMAO", "do it again!!", "10/10 landing", "haha loser"],
            Tier.Frenemies => ["ouch.", "that looked bad", "did u see that??"],
            _ => ["NOOO", "omg r u ok??", "be gentle with them!!", "MY FRIEND"],
        };
        witness.React(lines[Random.Shared.Next(lines.Length)], tier <= Tier.Rivals);
    }

    ImageSource Picture(string name) => pictures.TryGetValue(name, out var picture) ? picture : PetView.Icon(Critter.All.First(c => c.Name == name));

    public void OpenMenu() => OpenMenu(clicked);

    public void OpenMenu(Pet pet)
    {
        clicked = pet;
        menu.Fill(Critter.All.Select(c => c.Name).Concat(pictures.Keys).Select(name => (name, Picture(name))), windows.Select(w => w.Pet.Name).ToHashSet(), quiet, bonds.Summary(pet.Name, windows.Select(w => w.Pet.Name)));
        var spot = Native.Cursor;
        var near = new Rect(pet.X, pet.Y, Pet.W, Pet.H).Contains(spot) ? spot : new Point(pet.X + Pet.W / 2, pet.Y + Pet.H / 2);
        Theme.Place(menu, near.X, near.Y);
        menu.Ask.Focus();
    }

    public void OpenChat(Pet pet)
    {
        chat.Wear(pet, Picture(pet.Name));
        Theme.Place(chat, pet.X + Pet.W, pet.Y + 14 * Pet.Px);
        chat.Entry.Focus();
    }

    async void PeekNow(Pet pet)
    {
        // Only the first critter peeks, so a full house doesn't mean more screenshots.
        if (pet != windows[0].Pet || !settings.Peek || quiet || pet.Busy || !Fo.HasKey) return;
        try
        {
            pet.Say("*peeks*");
            var names = windows.Select(w => w.Pet.Name).ToList();
            if (names.Count > 1)
            {
                // A full house has 66 pairs, so Fo hears about a few of them each time.
                var about = string.Join("\n", names.SelectMany((a, i) => names.Skip(i + 1).Select(b => (a, b))).OrderBy(_ => Random.Shared.Next()).Take(12).Select(pair => { var (a, b) = pair; return $"{a} and {b}: {bonds.Of(a, b).ToString().ToLowerInvariant()}"; }));
                if (beef.LastFights != "") about += "\nLast fights: " + beef.LastFights;
                var topics = await Peek.Banter(Native.ScreenJpeg(), about, names);
                if (!settings.Peek) return;
                beef.Hear(topics, clock.Elapsed.TotalSeconds);
                // Only the first 3 chats are about the user.
                gossip = string.Join(" / ", topics.Take(3).SelectMany(t => t.Chat.Lines));
                WriteMore();
                return;
            }
            var tease = await Peek.Tease(Native.ScreenJpeg());
            if (tease != "" && settings.Peek) pet.Say(tease);
        }
        catch (Exception) { }
    }
}

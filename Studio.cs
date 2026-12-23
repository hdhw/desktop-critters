namespace DesktopCritters;

// What the TV shows right now. Equal screens are only drawn once.
public readonly record struct Screen(Show Show, Rect Spot, double Open, string Caption, bool Broken, int Tick);

// Airs one show at a time: it finds a cast, seats everyone else outside the TV, and plays the script beat by beat.
public sealed class Studio
{
    enum Stage { Off, Gathering, Intro, Playing, Credits, Broken }

    public const double Wide = 640, Tall = 300;
    const double Seat = 20 * Pet.Px, Fade = 0.35;
    static readonly string[] Credits = ["the end!!", "to be continued... maybe", "no critters were harmed. much.", "filmed in front of a live taskbar"];
    readonly Random random = new();
    Dictionary<string, Pet> cast = [];
    List<Pet> crowd = [];
    Dictionary<Pet, double> marks = [];
    Beat[] beats = [];
    Beat beat;
    Show show = Show.All[0];
    Stage stage;
    Rect spot;
    Pet? last;
    string caption = "";
    double since, length, opened, middle, nextHit, nextAt = 900;
    int at;
    bool nice, fighting;

    public bool Active => stage != Stage.Off;
    public Screen? Screen { get; private set; }
    void Enter(Stage next, double now) => (stage, since) = (next, now);

    public static bool CanDo(Beat beat) => beat.Who is "*" or "crowd"
        ? beat.Do is "" or "laugh" or "clap" or "gasp"
        : beat.Do is "" or "near" or "away" or "back" or "fly" or "love" or "hop" or "eat" or "trick" or "fight" or "mad" or "stare" or "panic" or "cuddle" || Move(beat.Do) != null;

    // Moves that wander off by themselves would leave the set.
    static Pet.Quirk? Move(string name) => Enum.TryParse<Pet.Quirk>(name, true, out var move) && move is not (Pet.Quirk.Zoomies or Pet.Quirk.Balloon or Pet.Quirk.Magic or Pet.Quirk.Trick) ? move : null;

    // Picks a random show if none is wanted. An episode number is only for tests and previews.
    public bool Start(Show? wanted, IEnumerable<Pet> pets, double now, bool asked, bool playNice, int episode = -1)
    {
        if (Active) return false;
        var ready = pets.Where(p => asked ? p.Available : p.Free).OrderBy(_ => random.Next())
            .GroupBy(p => p.Area).OrderByDescending(g => g.Count()).FirstOrDefault()?.ToList() ?? [];
        var choices = Show.All.Where(s => s.Cast <= ready.Count && (wanted == null || s == wanted)).ToArray();
        if (choices.Length == 0) return false;
        show = choices[random.Next(choices.Length)];
        nice = playNice;
        cast = ready.Take(show.Cast).Select((pet, i) => (pet, i)).ToDictionary(p => "abc"[p.i].ToString(), p => p.pet);

        var area = ready[0].Area;
        var perSide = Math.Max(0, (int)((area.Width - Wide) / 2 / Seat));
        crowd = ready.Skip(show.Cast).Take(perSide * 2).ToList();
        var half = Wide / 2 + (crowd.Count + 1) / 2 * Seat;
        var center = Math.Clamp(ready.Average(p => p.X) + Pet.W / 2, area.Left + half, Math.Max(area.Left + half, area.Right - half));
        spot = new Rect(center - Wide / 2, area.Bottom - Tall, Wide, Tall);
        marks = [];
        double[] places = show.Cast == 2 ? [-95, 95] : [-190, 0, 190];
        foreach (var (pet, i) in cast.Values.Select((pet, i) => (pet, i))) marks[pet] = center + places[i] - Pet.W / 2;
        // The crowd sits outside the TV, so nobody has to cross the set for a seat.
        crowd = crowd.OrderBy(p => p.X).ToList();
        var left = (crowd.Count + 1) / 2;
        for (var i = 0; i < crowd.Count; i++)
            marks[crowd[i]] = center - Pet.W / 2 + (i < left ? -Wide / 2 - Seat * (left - i - 0.5) : Wide / 2 + Seat * (i - left + 0.5));
        foreach (var (pet, mark) in marks)
        {
            pet.Engage(Role.Meet);
            pet.GoTo(mark, true);
        }
        for (var i = 0; i < show.Cast; i++) cast["abc"[i].ToString()].Costume = show.Costumes[i];

        beats = Beat.Read(show.Episodes[episode < 0 ? random.Next(show.Episodes.Length) : episode]);
        (caption, opened, at, last, fighting) = ("starting soon...", now, 0, null, false);
        Enter(Stage.Gathering, now);
        return true;
    }

    // Fills in names and snacks, in capitals when the script shouts them, then settles each [this|that].
    string Fill(string line)
    {
        foreach (var (role, pet) in cast) line = Put(line, role, pet.Name.ToLowerInvariant());
        line = Put(Put(line, "food", Trick.Of(cast["a"].Name).Food), "yum", Trick.Of(cast["b"].Name).Food);
        for (int from; (from = line.IndexOf('[')) >= 0;)
        {
            var to = line.IndexOf(']', from);
            var options = line[(from + 1)..to].Split('|');
            line = line[..from] + options[random.Next(options.Length)] + line[(to + 1)..];
        }
        return line;
        static string Put(string line, string key, string word) => line.Replace($"{{{key}}}", word).Replace($"{{{key.ToUpperInvariant()}}}", word.ToUpperInvariant());
    }

    static double Reading(string line) => line == "" ? 0 : Math.Max(1.7, line.Length * 0.07);

    void Play(double now)
    {
        beat = beats[at++];
        var line = Fill(beat.Line);
        length = Reading(line) + 0.3;
        Enter(Stage.Playing, now);
        if (beat.Who == "*") { caption = line; return; }
        if (beat.Who == "crowd") { React(line); return; }

        var actors = beat.Who.Split('+').Select(role => cast[role]).ToArray();
        var actor = actors[0];
        var other = actors.Length > 1 ? actors[1] : last != null && last != actor ? last : cast.Values.First(p => p != actor);
        last = actor;
        caption = actor.Quiet && line != "" ? $"{actor.Name.ToLowerInvariant()}: {line}" : "";
        var role = beat.Do switch { "mad" => Role.Mad, "stare" => Role.Stare, "panic" => Role.Wobble, "cuddle" => Role.Cuddle, _ => Role.Star };
        actor.Engage(role, other.X);
        if (actors.Length > 1) other.Engage(role, actor.X);
        double side = actor.X < other.X ? -1 : 1, away = marks[actor] < spot.X + (Wide - Pet.W) / 2 ? -1 : 1;
        switch (beat.Do)
        {
            case "near": actor.GoTo(other.X + side * Seat); break;
            case "cuddle":
                actor.GoTo(other.X + side * 16 * Pet.Px);
                length = Math.Max(length, 3);
                break;
            case "away": actor.GoTo(Math.Clamp(marks[actor] + away * 320, actor.Area.Left, actor.Area.Right - Pet.W), true); break;
            case "back": actor.GoTo(marks[actor], true); break;
            case "love": actor.Love(); break;
            case "hop": actor.Hop(); break;
            case "eat": actor.Nibble(); length = Math.Max(length, 3.4); break;
            case "trick": actor.DoTrick(); length = 2.6; break;
            case "fly": actor.Launch(away * 90 * Pet.Px, line); return;
            case "fight" when nice:
                foreach (var pet in actors) pet.Do(Pet.Quirk.Dance);
                length = 2.6;
                break;
            case "fight":
                foreach (var pet in actors) pet.Engage(Role.Brawl);
                (fighting, middle, nextHit) = (true, (actor.X + other.X) / 2, now);
                return;
            default:
                if (Move(beat.Do) is not { } move) break;
                actor.Do(move);
                length = Math.Max(length, 2.6);
                break;
        }
        if (line != "") actor.Say(line, Reading(line));
    }

    void React(string line)
    {
        var sound = beat.Do switch { "clap" => Sound.Clap, "gasp" => Sound.Gasp, _ => Sound.Laugh };
        length = Math.Max(length, 1.9);
        if (crowd.Count == 0) caption = beat.Do switch { "clap" => "[applause]", "gasp" => "[gasps]", _ => "[laughter]" };
        else if (line != "") crowd[random.Next(crowd.Count)].Say(line, Reading(line));
        if (beat.Do is "laugh" or "clap") foreach (var pet in crowd) pet.Hop();
        cast["a"].Make(sound);
    }

    void Release()
    {
        foreach (var pet in marks.Keys)
        {
            pet.Costume = null;
            pet.Disengage();
        }
        (marks, crowd) = ([], []);
    }

    void End(double now)
    {
        Release();
        nextAt = now + 1200 + random.NextDouble() * 1200;
        (Screen, caption) = (null, "");
        Enter(Stage.Off, now);
    }

    public void Step(double now, IReadOnlyList<Pet> pets, bool busy, double idle, bool playNice)
    {
        if (!Active)
        {
            // Airs by itself only while nobody is using the PC, since the TV covers part of the screen.
            if (busy || now < nextAt || idle is < 15 or > 55 || pets.Any(p => p.Quiet)) return;
            nextAt = now + 20;
            Start(null, pets, now, false, playNice);
            return;
        }
        crowd.RemoveAll(p => !pets.Contains(p) || p.Role == Role.None);
        if (stage != Stage.Broken && cast.Values.Any(p => !pets.Contains(p) || p.Role == Role.None)) Break(now);
        var time = now - since;
        switch (stage)
        {
            case Stage.Gathering:
                if (time > 40) Break(now);
                else if (cast.Values.Concat(crowd).All(p => p.Arrived))
                {
                    var center = spot.X + (Wide - Pet.W) / 2;
                    foreach (var pet in cast.Values.Concat(crowd)) pet.Engage(Role.Star, center);
                    caption = Fill("starring {a} and {b}" + (show.Cast > 2 ? " and {c}" : ""));
                    cast["a"].Make(Sound.Jingle);
                    Enter(Stage.Intro, now);
                }
                break;
            case Stage.Intro:
                if (time > 2.4) Play(now);
                break;
            case Stage.Playing:
                if (time > 30) { Break(now); break; }
                if (fighting)
                {
                    var pair = beat.Who.Split('+').Select(role => cast[role]).ToArray();
                    Beef.Tangle(pair[0], pair[1], middle, time, now);
                    if (now > nextHit)
                    {
                        pair[random.Next(2)].Say(Beef.Hits[random.Next(Beef.Hits.Length)], 0.6, Sound.Bonk);
                        nextHit = now + 0.6;
                    }
                    if (time < 3) break;
                    fighting = false;
                    foreach (var pet in pair)
                    {
                        pet.Engage(Role.Star);
                        pet.GoTo(marks[pet]);
                    }
                }
                if (time < length || cast.Values.Any(p => !p.Arrived || p.Falling || p.GettingUp)) break;
                if (at < beats.Length) { Play(now); break; }
                caption = Credits[random.Next(Credits.Length)];
                foreach (var pet in cast.Values) pet.Hop();
                Enter(Stage.Credits, now);
                break;
            case Stage.Credits or Stage.Broken:
                if (time > 3) { End(now); return; }
                break;
        }
        var open = Math.Min(1, (now - opened) / Fade);
        if (stage is Stage.Credits or Stage.Broken) open = Math.Min(open, (3 - (now - since)) / Fade);
        Screen = new(show, spot, Math.Clamp(open, 0, 1), caption, stage == Stage.Broken, (int)(now * (stage == Stage.Broken ? 10 : 1.5)) % 1000);
    }

    // Someone grabbed an actor, or an actor went home.
    void Break(double now)
    {
        Release();
        (caption, fighting) = ("we are having crittical difficulties", false);
        Enter(Stage.Broken, now);
    }
}

namespace DesktopCritters;

public enum Role { None, Meet, Chat, Cuddle, Stare, Mad, Brawl, Tower, Wobble, Star }

// Runs at most one meeting at a time: a chat, or a weird look that may end in a dust cloud. Bonds.cs remembers how it went.
public sealed class Beef(Bonds bonds)
{
    enum Stage { None, Meeting, Chatting, Cuddling, Staring, Peace, Brawling, Flying, Sorry }

    static readonly string[] Huh = ["what r u looking at??", "problem???", "why u staring", "excuse me??", "u wanna go??"];
    static readonly string[] Peaceful = ["oh. ur cute", "nvm, nice face", "just admiring u", "u had a crumb"];
    public static readonly string[] Hits = ["BONK!", "POW!", "bap bap bap", "SMACK!", "boof!"];
    static readonly string[] Grudge = ["this isn't over", "hmph!!", "i'll remember this"];
    static readonly string[] Warm = ["so warm...", "*snuggle*", "5 more minutes", "ur so soft"];
    static readonly string[] Won = ["HAH!", "undefeated", "too easy", "who's tiny now"];
    static readonly string[] Lost = ["ow ow ow", "i let u win", "rematch. later.", "my pixels..."];

    const double Gap = 24 * Pet.Px;
    readonly Random random = new();
    Stage stage;
    Pet? first, second;
    double since, nextAt = 45, nextHit, middle;
    bool willFight;
    Chat? chat;
    int said, crowd = 2;
    double lineEnds;
    List<Topic> topics = [];
    readonly List<string> fights = [];

    // Told to Fo, so critters can bring it up later.
    public string LastFights => string.Join("; ", fights);

    public void Hear(List<Topic> fresh, double now) => (topics, nextAt) = (fresh, Math.Min(nextAt, now));


    public bool Active => stage != Stage.None;
    public bool Brawling => stage == Stage.Brawling;

    string Any(string[] lines) => lines[random.Next(lines.Length)];
    void Enter(Stage next, double now) => (stage, since) = (next, now);

    static string News(Tier tier) => tier switch
    {
        Tier.Enemies => "we're ENEMIES now",
        Tier.Rivals => "ur my rival now",
        Tier.Frenemies => "ur... okay i guess",
        Tier.Friends => "we're friends now!!",
        _ => "BESTIES FOREVER <3",
    };

    // Everyone free dances to one song. Answers whether there was anyone to dance.
    public static bool Party(IEnumerable<Pet> pets, bool asked = false)
    {
        var dancers = pets.Where(p => asked ? p.Available : p.Free).ToList();
        foreach (var pet in dancers) pet.Party();
        dancers.FirstOrDefault()?.Say("PARTY!!!", 3, Sound.Song);
        return dancers.Count > 0;
    }

    // One frame of a dust cloud fight.
    public static void Tangle(Pet a, Pet b, double middle, double time, double now)
    {
        var close = Math.Max(5 * Pet.Px, Gap / 2 * (1 - time * 3));
        var left = a.X < b.X ? -1 : 1;
        a.PutAt(middle + left * close + Math.Sin(now * 31) * 7);
        b.PutAt(middle - left * close + Math.Sin(now * 37 + 2) * 7);
    }

    // The worse two critters get along, the likelier a meeting starts with a stare instead of a chat.
    static double StareChance(Tier tier) => tier switch { Tier.Enemies => 0.6, Tier.Rivals => 0.4, Tier.Frenemies => 0.2, Tier.Friends => 0.07, _ => 0.02 };

    public void StartChat(Pet asker, Pet other, double now)
    {
        var choices = Chat.All[bonds.Of(asker.Name, other.Name)];
        Start(asker, other, now, false, choices[random.Next(choices.Length)]);
    }

    public void Start(Pet starer, Pet other, double now, bool fight, Chat? talk = null)
    {
        (first, second, willFight, chat, said, lineEnds) = (starer, other, fight, talk, 0, 0);
        var area = other.Area;
        var side = starer.X < other.X ? -Gap : Gap;
        if (other.X + side < area.Left || other.X + side > area.Right - Pet.W) side = -side;
        other.Engage(Role.Meet);
        starer.Engage(Role.Meet);
        starer.GoTo(other.X + side);
        Enter(Stage.Meeting, now);
    }

    void Stop(double now)
    {
        first?.Disengage();
        second?.Disengage();
        (first, second, nextAt) = (null, null, now + (45 + random.NextDouble() * 90) / (1 + 0.15 * (crowd - 2)));
        Enter(Stage.None, now);
    }

    public void Step(double now, IReadOnlyList<Pet> pets, bool allowed)
    {
        if (stage == Stage.None)
        {
            if (now < nextAt) return;
            nextAt = now + 5;
            var free = pets.Where(p => p.Free).OrderBy(_ => random.Next()).ToList();
            if (free.Count < 2) return;
            crowd = Math.Max(2, pets.Count);
            if (free.Count > 2 && random.Next(9) == 0)
            {
                Party(free);
                return;
            }
            // Only critters standing on the same floor of the same screen can meet.
            static bool Near(Pet p, Pet q) => p != q && p.Area == q.Area && Math.Abs(p.Y - q.Y) < 2;
            var starer = free[0];
            var other = free.Find(p => Near(p, starer));
            if (allowed && other != null && random.NextDouble() < StareChance(bonds.Of(starer.Name, other.Name)))
            {
                Start(starer, other, now, random.Next(4) != 0);
                return;
            }
            if (starer.Quiet) return;
            foreach (var topic in topics)
            {
                if (free.Find(p => p.Name == topic.A) is not { } asker || free.Find(p => p.Name == topic.B) is not { } friend || !Near(asker, friend)) continue;
                topics.Remove(topic);
                Start(asker, friend, now, false, topic.Chat);
                return;
            }
            if (other != null) StartChat(starer, other, now);
            return;
        }
        Pet a = first!, b = second!;
        // Picking one up, closing one, or going to the menu's play nice switch breaks it up.
        if ((!allowed && chat == null) || !pets.Contains(a) || !pets.Contains(b) || a.Role == Role.None || b.Role == Role.None)
        {
            if (stage == Stage.Brawling) foreach (var pet in new[] { a, b }) if (pet.Held) pet.Say("THEY started it!!");
            Stop(now);
            return;
        }
        var time = now - since;
        switch (stage)
        {
            case Stage.Meeting:
                if (a.Arrived && chat != null)
                {
                    var mad = bonds.Of(a.Name, b.Name) == Tier.Enemies;
                    a.Engage(mad ? Role.Stare : Role.Chat, b.X);
                    b.Engage(mad ? Role.Stare : Role.Chat, a.X);
                    Enter(Stage.Chatting, now);
                }
                else if (a.Arrived)
                {
                    a.Engage(Role.Stare, b.X);
                    b.Engage(Role.Meet, a.X);
                    a.Say("...", 2.2);
                    Enter(Stage.Staring, now);
                }
                else if (time > 60) Stop(now);
                break;
            case Stage.Chatting:
                if (now < lineEnds) break;
                if (said < chat!.Lines.Length)
                {
                    var line = chat.Lines[said].Replace("{a}", a.Name.ToLowerInvariant()).Replace("{b}", b.Name.ToLowerInvariant()).Replace("{food}", Trick.Of(a.Name).Food);
                    var reading = Math.Max(2.2, line.Length * 0.07);
                    (said++ % 2 == 0 ? a : b).Say(line, reading);
                    lineEnds = now + reading + 0.2;
                    break;
                }
                var news = bonds.Change(a.Name, b.Name, chat.Feeling);
                if (chat.Feeling > 0 && bonds.Of(a.Name, b.Name) >= Tier.Friends) { a.Love(); b.Love(); }
                if (news is { } status) a.Say(News(status), 3);
                else if (chat.Feeling > 0 && bonds.Of(a.Name, b.Name) >= Tier.Friends && random.Next(2) == 0)
                {
                    a.Engage(Role.Cuddle, b.X);
                    b.Engage(Role.Cuddle, a.X);
                    a.GoTo(b.X + (a.X < b.X ? -16 : 16) * Pet.Px);
                    b.Say(Any(Warm), 4);
                    Enter(Stage.Cuddling, now);
                    break;
                }
                Stop(now);
                break;
            case Stage.Cuddling:
                if (time < 7) break;
                bonds.Change(a.Name, b.Name, 3);
                Stop(now);
                break;
            case Stage.Staring:
                if (time > 1.4 && b.Role != Role.Mad)
                {
                    b.Engage(Role.Mad, a.X);
                    b.Say(Any(Huh), 2);
                }
                if (time < 3.2) break;
                if (willFight)
                {
                    (middle, nextHit) = ((a.X + b.X) / 2, now);
                    a.Engage(Role.Brawl, b.X);
                    b.Engage(Role.Brawl, a.X);
                    Enter(Stage.Brawling, now);
                }
                else
                {
                    a.Say(Any(Peaceful));
                    Enter(Stage.Peace, now);
                }
                break;
            case Stage.Peace:
                if (time < 1.4) break;
                b.Love(bonds.Change(a.Name, b.Name, 6) is { } kinder ? News(kinder) : "aw. sorry <3");
                a.Love();
                Stop(now);
                break;
            case Stage.Brawling:
                var left = a.X < b.X ? -1 : 1;
                Tangle(a, b, middle, time, now);
                if (now > nextHit)
                {
                    (random.Next(2) == 0 ? a : b).Say(Any(Hits), 0.6, Sound.Bonk);
                    nextHit = now + 0.6;
                }
                if (time < 3.4) break;
                var aWins = random.Next(2) == 0;
                bonds.Change(a.Name, b.Name, -12);
                fights.Add($"{(aWins ? a : b).Name} beat {(aWins ? b : a).Name}");
                if (fights.Count > 4) fights.RemoveAt(0);
                a.Launch(left * (aWins ? 60 : 130) * Pet.Px, Any(aWins ? Won : Lost));
                b.Launch(-left * (aWins ? 130 : 60) * Pet.Px, Any(aWins ? Lost : Won));
                Enter(Stage.Flying, now);
                break;
            case Stage.Flying:
                if (a.Falling || b.Falling || a.GettingUp || b.GettingUp) since = now;
                else if (time > 0.4 && bonds.Of(a.Name, b.Name) == Tier.Enemies)
                {
                    b.Say(Any(Grudge));
                    Stop(now);
                }
                else if (time > 0.4)
                {
                    a.Engage(Role.Meet, b.X);
                    b.Engage(Role.Meet, a.X);
                    a.Say("...sorry for staring", 3);
                    Enter(Stage.Sorry, now);
                }
                break;
            case Stage.Sorry:
                if (time < 2) break;
                bonds.Change(a.Name, b.Name, 4);
                b.Love("we good? <3");
                a.Love();
                Stop(now);
                break;
        }
    }
}

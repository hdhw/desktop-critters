namespace DesktopCritters;

public enum Role { None, Meet, Stare, Mad, Brawl }

// Runs at most one squabble at a time: a weird look, maybe a dust cloud, and always making up afterwards.
public sealed class Beef
{
    enum Stage { None, Meeting, Staring, Peace, Brawling, Flying, Sorry }

    static readonly string[] Huh = ["what r u looking at??", "problem???", "why u staring", "excuse me??", "u wanna go??"];
    static readonly string[] Peaceful = ["oh. ur cute", "nvm, nice face", "just admiring u", "u had a crumb"];
    static readonly string[] Hits = ["BONK!", "POW!", "bap bap bap", "SMACK!", "boof!"];
    static readonly string[] Won = ["HAH!", "undefeated", "too easy", "who's tiny now"];
    static readonly string[] Lost = ["ow ow ow", "i let u win", "rematch. later.", "my pixels..."];

    const double Gap = 24 * Pet.Px;
    readonly Random random = new();
    Stage stage;
    Pet? first, second;
    double since, nextAt = 45, nextHit, middle;
    bool willFight;

    public bool Active => stage != Stage.None;
    public bool Brawling => stage == Stage.Brawling;

    string Any(string[] lines) => lines[random.Next(lines.Length)];
    void Enter(Stage next, double now) => (stage, since) = (next, now);

    public void Start(Pet starer, Pet other, double now, bool fight)
    {
        (first, second, willFight) = (starer, other, fight);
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
        (first, second, nextAt) = (null, null, now + 90 + random.NextDouble() * 150);
        Enter(Stage.None, now);
    }

    public void Step(double now, IReadOnlyList<Pet> pets, bool allowed)
    {
        if (stage == Stage.None)
        {
            if (!allowed || now < nextAt) return;
            nextAt = now + 5;
            var free = pets.Where(p => p.Free).OrderBy(_ => random.Next()).ToList();
            if (free.Count < 2) return;
            var starer = free[0];
            // Only critters standing on the same floor of the same screen can meet.
            if (free.Skip(1).FirstOrDefault(p => p.Area == starer.Area && Math.Abs(p.Y - starer.Y) < 2) is { } other)
                Start(starer, other, now, random.Next(4) != 0);
            return;
        }
        Pet a = first!, b = second!;
        // Picking one up, closing one, or going to the menu's play nice switch breaks it up.
        if (!allowed || !pets.Contains(a) || !pets.Contains(b) || a.Role == Role.None || b.Role == Role.None)
        {
            if (stage == Stage.Brawling) foreach (var pet in new[] { a, b }) if (pet.Held) pet.Say("THEY started it!!");
            Stop(now);
            return;
        }
        var time = now - since;
        switch (stage)
        {
            case Stage.Meeting:
                if (a.Arrived)
                {
                    a.Engage(Role.Stare, b.X);
                    b.Engage(Role.Meet, a.X);
                    a.Say("...", 2.2);
                    Enter(Stage.Staring, now);
                }
                else if (time > 60) Stop(now);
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
                b.Love("aw. sorry <3");
                a.Love();
                Stop(now);
                break;
            case Stage.Brawling:
                var close = Math.Max(5 * Pet.Px, Gap / 2 * (1 - time * 3));
                var left = a.X < b.X ? -1 : 1;
                a.PutAt(middle + left * close + Math.Sin(now * 31) * 7);
                b.PutAt(middle - left * close + Math.Sin(now * 37 + 2) * 7);
                if (now > nextHit)
                {
                    (random.Next(2) == 0 ? a : b).Say(Any(Hits), 0.6);
                    nextHit = now + 0.6;
                }
                if (time < 3.4) break;
                var aWins = random.Next(2) == 0;
                a.Launch(left * (aWins ? 60 : 130) * Pet.Px, Any(aWins ? Won : Lost));
                b.Launch(-left * (aWins ? 130 : 60) * Pet.Px, Any(aWins ? Lost : Won));
                Enter(Stage.Flying, now);
                break;
            case Stage.Flying:
                if (a.Falling || b.Falling) since = now;
                else if (time > 2.8)
                {
                    a.Engage(Role.Meet, b.X);
                    b.Engage(Role.Meet, a.X);
                    a.Say("...sorry for staring", 3);
                    Enter(Stage.Sorry, now);
                }
                break;
            case Stage.Sorry:
                if (time < 2) break;
                b.Love("friends? <3");
                a.Love();
                Stop(now);
                break;
        }
    }
}

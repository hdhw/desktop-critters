namespace DesktopCritters;

public enum Game { Tower, Parade, Tag }

// Runs one group activity at a time. Picking up a member breaks it up, and a tower comes down.
public sealed class Troupe(Bonds bonds)
{
    enum Stage { None, Gathering, Climbing, Holding, Toppling, Marching, Chasing, Resting }

    const double Step1 = 12 * Pet.Px, Gap = 20 * Pet.Px;
    static readonly string[] Falls = ["TIMBERRR", "aaa my tower", "worth it", "who sneezed??", "again!!"];
    readonly Random random = new();
    List<Pet> cast = [];
    Stage stage;
    Game game;
    double since, nextAt = 150, startX, shift;
    int level, rounds;

    public bool Active => stage != Stage.None;
    public bool Climbed => stage == Stage.Holding;
    void Enter(Stage next, double now) => (stage, since) = (next, now);
    static double Floor(Pet pet) => pet.Area.Bottom - Pet.H;

    public bool Start(Game wanted, IEnumerable<Pet> pets, double now, bool asked)
    {
        if (Active) return false;
        var ready = pets.Where(p => asked ? p.Available : p.Free).OrderBy(_ => random.Next())
            .GroupBy(p => p.Area).OrderByDescending(g => g.Count()).FirstOrDefault()?.ToList() ?? [];
        if (ready.Count < 2) return false;
        var area = ready[0].Area;
        double room = Math.Max(area.Left, area.Right - Pet.W);
        var most = wanted switch
        {
            Game.Tower => Math.Clamp((int)((area.Height - Pet.H) / Step1), 2, 5),
            Game.Parade => Math.Max(2, (int)((room - area.Left) * 0.7 / Gap)),
            _ => 2,
        };
        cast = ready.Take(most).ToList();
        (game, level, rounds) = (wanted, 1, 0);
        if (game == Game.Tag && bonds.Of(cast[0].Name, cast[1].Name) == Tier.Enemies && !asked) return false;
        foreach (var pet in cast) pet.Engage(Role.Meet);
        if (game == Game.Tower)
        {
            cast[0].Say("critter tower!!", 3);
            for (var i = 1; i < cast.Count; i++)
            {
                var side = cast[i].X < cast[0].X ? -1 : 1;
                cast[i].GoTo(Math.Clamp(cast[0].X + side * (14 + i * 6) * Pet.Px, area.Left, room));
            }
        }
        if (game == Game.Parade)
        {
            cast = cast.OrderBy(p => p.X).ToList();
            for (var i = 0; i < cast.Count; i++) cast[i].GoTo(area.Left + i * Gap);
            shift = room - area.Left - (cast.Count - 1) * Gap;
            cast[^1].Say("line up!!", 3);
        }
        if (game == Game.Tag) Chase(now);
        else Enter(Stage.Gathering, now);
        return true;
    }

    void Chase(double now)
    {
        Pet chaser = cast[rounds % 2], runner = cast[1 - rounds % 2];
        double left = runner.Area.Left, room = Math.Max(left, runner.Area.Right - Pet.W);
        runner.GoTo(runner.X - left > room - runner.X ? left : room, true);
        chaser.Say(rounds == 0 ? "tag! ur it... run!!" : "my turn >:3", 2);
        runner.Say("eeeee!!", 2, Sound.Squeak);
        Enter(Stage.Chasing, now);
    }

    void Stop(double now)
    {
        foreach (var pet in cast.Where(p => p.Role != Role.None))
        {
            if (!pet.Falling && pet.Y < Floor(pet) - 2) pet.Launch((random.NextDouble() - 0.5) * 80 * Pet.Px, "woah!!", 40);
            pet.Disengage();
        }
        cast = [];
        nextAt = now + 150 + random.NextDouble() * 200;
        Enter(Stage.None, now);
    }

    public void Step(double now, IReadOnlyList<Pet> pets, bool busy)
    {
        if (stage == Stage.None)
        {
            if (busy || now < nextAt) return;
            nextAt = now + 10;
            Start((Game)random.Next(3), pets, now, false);
            return;
        }
        if (stage != Stage.Toppling && cast.Any(p => !pets.Contains(p) || p.Role == Role.None))
        {
            Stop(now);
            return;
        }
        var time = now - since;
        var bottom = cast[0];
        switch (stage)
        {
            case Stage.Gathering:
                if (time > 40) Stop(now);
                else if (cast.All(p => p.Arrived))
                {
                    if (game == Game.Tower) { startX = cast[1].X; cast[1].Say("hup!", 0.8, Sound.Boing); Enter(Stage.Climbing, now); break; }
                    cast[^1].Say("FOLLOW ME!!", 3, Sound.Song);
                    foreach (var pet in cast) pet.GoTo(pet.X + shift);
                    Enter(Stage.Marching, now);
                }
                break;
            case Stage.Climbing:
                var climber = cast[level];
                var part = Math.Min(1, time / 0.55);
                var goal = Floor(bottom) - level * Step1;
                climber.PutAt(startX + (bottom.X - startX) * part, Floor(bottom) + (goal - Floor(bottom)) * part - Math.Sin(part * Math.PI) * 14 * Pet.Px);
                if (time < 0.8) break;
                climber.Engage(Role.Tower);
                if (++level < cast.Count)
                {
                    startX = cast[level].X;
                    cast[level].Say("hup!", 0.8, Sound.Boing);
                    Enter(Stage.Climbing, now);
                    break;
                }
                bottom.Engage(Role.Tower);
                cast[^1].Say("KING OF THE WORLD", 3.5, Sound.Twinkle);
                startX = bottom.X;
                Enter(Stage.Holding, now);
                break;
            case Stage.Holding:
                // It sways more and more, and the top sways the most.
                var sway = Math.Min(1, time / 2) * (time < 4.5 ? 0.7 : 0.7 + (time - 4.5) * 1.6);
                for (var i = 1; i < cast.Count; i++) cast[i].PutAt(startX + Math.Sin(time * 2.6) * i * sway * Pet.Px, Floor(bottom) - i * Step1);
                if (time > 4.5 && bottom.Role == Role.Tower)
                {
                    foreach (var pet in cast) pet.Engage(Role.Wobble);
                    bottom.Say("uh oh", 1.6, Sound.Gasp);
                }
                if (time < 6.2) break;
                for (var i = 1; i < cast.Count; i++) cast[i].Launch((i % 2 == 0 ? 1 : -1) * (30 + i * 22) * Pet.Px, Falls[random.Next(Falls.Length)], 60);
                bottom.Engage(Role.Meet);
                bottom.Say("my back...");
                Enter(Stage.Toppling, now);
                break;
            case Stage.Toppling:
                if (time > 12 || !cast.Any(p => pets.Contains(p) && (p.Falling || p.GettingUp))) Stop(now);
                break;
            case Stage.Marching:
                if (time > 1.5 && rounds++ == 0) cast[0].Say("wait for meee", 3);
                if (time > 40 || cast.All(p => p.Arrived))
                {
                    foreach (var pet in cast) pet.Love();
                    cast[0].Say("best parade ever", 4, Sound.Twinkle);
                    Stop(now);
                }
                break;
            case Stage.Chasing:
                Pet chaser = cast[rounds % 2], runner = cast[1 - rounds % 2];
                if (time > 0.6) chaser.GoTo(runner.X, true);
                if (time > 20) Stop(now);
                if (time < 1 || Math.Abs(chaser.X - runner.X) > 15 * Pet.Px) break;
                foreach (var pet in cast) pet.Engage(Role.Meet, pet == chaser ? runner.X : chaser.X);
                chaser.Say("GOT U!!", 1.4, Sound.Pop);
                rounds++;
                Enter(Stage.Resting, now);
                break;
            case Stage.Resting:
                if (time < 1.5) break;
                if (rounds < 3) { Chase(now); break; }
                bonds.Change(cast[0].Name, cast[1].Name, 5);
                cast[0].Love();
                cast[1].Love("good game!!");
                Stop(now);
                break;
        }
    }
}

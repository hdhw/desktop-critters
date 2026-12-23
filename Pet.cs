namespace DesktopCritters;

public enum Mood { Open, Happy, Closed, Scared, Dizzy, Stare, Angry, Adore }
public enum Fx { None, Hearts, Notes, Stars, Sparkles, Drops, Flames, Ink, Cloud, Bubbles, Butterfly }

// Everything the painter needs for one frame. Equal poses are only drawn once.
public readonly record struct Pose(string Name, double Angle, bool Flip, int Stride, double Wide, double Tall, int Flail, bool Rush, Mood Mood, bool Gasp,
    double Lift, bool Glow, double Lean, double LookX, double LookY, Fx Fx, double Phase, string Text, double Pop, bool Shadow, int Bowl);

// The critter's behavior, with no window attached, so it can be tested with a pretend clock and cursor.
public sealed class Pet(Func<double, double, Rect> workArea, Rect screens)
{
    public const double Px = 5, W = 220, H = 190;
    const double RoamAfter = 60, SleepAfter = 600;

    static readonly string[] Lines =
    [
        $"hi {Environment.UserName.ToLowerInvariant()} :3", "i live here now", "works on my corner", "have you tried petting it?", "drink some water pls",
        "you're absolutely right!\n...jk. or am i", "git commit -m 'nap'", "it's always DNS", "i read the logs.\nthe logs are sad", "cats good.", "ship it?",
        "my context window has\na nice view", "one more bug then bed", "thinking...", "stretch break? stretch break.", "you're doing great btw", "sit up straight!\n(me too)",
        "proud of you <3", "tiny but mighty", "is it snack time", "i made you a pixel: ▪",
    ];
    static readonly string[] Pokes = ["hehe", "!!", "again again", ":3", "boop received", "eep!", "boing", "<3"];
    static readonly string[] Pets = ["prrrr", "purrfect", "more pls", "so cozy", "mrrp <3", "best human"];
    static readonly string[] Thrown = ["AGAIN AGAIN", "ow. rude.", "10/10 flight", "i saw the taskbar\nup close", "wheeee"];
    static readonly string[] Gotcha = ["you're BACK", "don't DO that", "i wasn't doing anything", "AMBUSH!! hehe", "you scared me!!"];
    static readonly string[] Yum = ["yum!! thank u <3", "10/10 snack", "nom nom done", "you're my favorite", "*happy burp*"];
    static readonly string[] Maybe = ["okay... maybe later", "it's fine. i'm fine.", "i'll save it for later"];
    static readonly string[] Bumps = ["ow.", "nailed it", "10/10 landing", "gravity works"];

    enum Quirk { Dance, Yawn, Sneeze, Twirl, Bubbles, Butterfly, Hiccups, Zoomies, Trick }
    enum Meal { None, Asking, Eating }

    readonly Random random = new();
    readonly List<(double Time, Point Spot)> trail = [];
    double speed, drift, impact, angle, home, target, strokes;
    double landed = -9, hopped = -9, loved = -9, dizzy = -9, quirkStart = -9, saidAt = -9, sayUntil = -9;
    double blinkAt, walkAt, talkAt, quirkAt, hungryAt, mealAt, tripFrom, tripAt, peekAt, purred = -9, fallen = -99, lying, restless, partyEnds = -9;
    double? scaredAt;
    bool dragged, leaping, thrown, flip, traveling, zooming, arriving;
    Meal meal;
    Quirk quirk;
    string text = "";
    string? landingLine;
    Point? pointer;
    (Point Cursor, double X, double Y)? grab;

    public double X { get; private set; }
    public double Y { get; private set; }
    public double Now { get; private set; }
    public string Name { get; set; } = Critter.All[0].Name;
    public bool Quiet { get; set; }
    public bool Busy { get; set; }
    public bool Falling { get; private set; }
    public bool Roaming { get; private set; }
    public Role Role { get; private set; }
    // After a throw it lies where it landed, wobbles, and hops back up. Some get up on the second try.
    public bool GettingUp => Now - fallen < 2.4 + restless;
    public bool Partying => Now < partyEnds;
    double QuirkLength => quirk is Quirk.Bubbles or Quirk.Butterfly ? 5 : 2.4;
    public bool Held => grab != null;
    public bool Free { get; private set; }
    public bool Arrived => Math.Abs(target - X) <= 1;
    public bool Asking => meal == Meal.Asking;
    public bool Eating => meal == Meal.Eating;
    public bool Traveling => traveling;
    public bool Scared => scaredAt != null;
    public string Saying => Now < sayUntil ? text : "";
    public double Delay { get; private set; } = 15;
    public event Action? WantsToPeek;
    public event Action<Sound, string>? Noise;
    public event Action? Flopped;

    // Timers count from now, since critters can join long after the app opened.
    public void Start(double x, double y, double now = 0)
    {
        (X, Y, Now) = (x, y, now);
        home = target = x;
        (blinkAt, walkAt, talkAt, quirkAt) = (now + 3, now + Between(40, 120), now + Between(120, 420), now + Between(15, 40));
        (hungryAt, peekAt) = (now + Between(600, 2400), now + Between(60, 120));
    }

    double Between(double low, double high) => low + random.NextDouble() * (high - low);
    string Any(string[] lines) => lines[random.Next(lines.Length)];

    public void Say(string line, double seconds = 5, Sound sound = Sound.Talk)
    {
        if (Quiet) return;
        (text, saidAt, sayUntil) = (line, Now, Now + seconds);
        Make(sound, line);
    }

    void Make(Sound sound, string words = "")
    {
        // Petting repeats quickly, so let one purr finish before the next.
        if (Quiet || (sound == Sound.Purr && Now - purred < 0.9)) return;
        if (sound == Sound.Purr) purred = Now;
        Noise?.Invoke(sound, words);
    }

    // New critters fall in from the top of the screen.
    public void DropIn(string line)
    {
        Y = Area.Top;
        (Falling, arriving, landingLine, impact, speed) = (true, true, line, 0, 0);
    }

    public void Party()
    {
        StopTravel();
        (Role, meal, Roaming, quirkStart, target, home, partyEnds) = (Role.None, Meal.None, false, -9, X, X, Now + 6.4);
    }

    void Zoom()
    {
        var area = Area;
        double room = Math.Max(area.Left, area.Right - W);
        target = X - area.Left > room - X ? Between(area.Left, (area.Left + X) / 2) : Between((X + room) / 2, room);
        (traveling, zooming, tripFrom, tripAt) = (true, true, X, Now);
        Say("ZOOMIES!!", 3, Sound.Whoosh);
    }

    // Beef.cs directs a squabble through these.
    public void Engage(Role role, double? towards = null)
    {
        StopTravel();
        (Role, meal, quirkStart, target, home) = (role, Meal.None, -9, X, X);
        if (towards is { } other) flip = other > X;
    }

    public void Disengage()
    {
        if (Role == Role.None) return;
        Role = Role.None;
        if (!Falling && !Held) home = target = X;
        quirkAt = Math.Max(quirkAt, Now + 10);
    }

    public void GoTo(double x) => target = x;
    public void PutAt(double x) => X = target = home = Math.Clamp(x, Area.Left, Math.Max(Area.Left, Area.Right - W));

    public void Launch(double push, string line)
    {
        (Role, drift, speed, impact, angle) = (Role.Meet, push, -190 * Px, 0, 0);
        (Falling, thrown, landingLine) = (true, true, line);
    }

    public void Love(string? line = null)
    {
        loved = Now;
        if (line != null) Say(line, 5, Sound.Twinkle);
    }

    // Being hungry is only for fun: ignoring the bowl has no downside.
    public void AskForFood()
    {
        StopTravel();
        (meal, mealAt, quirkStart, target) = (Meal.Asking, Now, -9, X);
        Say($"{Trick.Of(Name).Food} pls?", 25);
    }

    public void Feed()
    {
        if (Falling || GettingUp || grab != null || Scared || Eating) return;
        (Role, partyEnds) = (Role.None, -9);
        StopTravel();
        (Roaming, meal, mealAt, quirkStart, target) = (false, Meal.Eating, Now, -9, X);
        hungryAt = Now + Between(3600, 5400);
        Say("nom nom nom", 3, Sound.Munch);
    }

    // Something surprising happened nearby.
    public void React(string line, bool happy)
    {
        if (!Free) return;
        if (happy) hopped = Now;
        Say(line, 3, happy ? Sound.Squeak : Sound.Gasp);
    }

    void StopTravel()
    {
        if (traveling) (traveling, zooming, home, target) = (false, false, X, X);
    }

    public void DoTrick()
    {
        var trick = Trick.Of(Name);
        (quirk, quirkStart) = (Quirk.Trick, Now);
        Say(trick.Line, 3, trick.Act switch
        {
            Act.Fly or Act.Roll => Sound.Flutter,
            Act.Slide => Sound.Whoosh,
            Act.Hide => Sound.Pop,
            Act.Puff => Sound.Puff,
            Act.Peck => Sound.Munch,
            _ => Sound.Boing,
        });
        if (!trick.Travels) return;
        var area = Area;
        double room = Math.Max(area.Left, area.Right - W), step = Between(25, 45) * Px;
        var goLeft = X - step >= area.Left && (X + step > room || random.Next(2) == 0);
        target = Math.Clamp(X + (goLeft ? -step : step), area.Left, room);
        (traveling, tripFrom, tripAt) = (true, X, Now);
    }

    public void Press(Point cursor)
    {
        trail.Clear();
        (Role, landingLine, fallen) = (Role.None, null, -99);
        (partyEnds, zooming, arriving) = (-9, false, false);
        grab = (cursor, X, Y);
        dragged = Falling;
        Falling = Roaming = leaping = thrown = traveling = false;
        target = home = X;
        (scaredAt, drift, angle, quirkStart) = (null, 0, 0, -9);
    }

    public void Drag(Point cursor)
    {
        if (grab is not var (from, x, y)) return;
        var moved = cursor - from;
        if (!dragged && Math.Abs(moved.X) + Math.Abs(moved.Y) <= 6) return;
        dragged = true;
        (X, Y) = (x + moved.X, y + moved.Y);
        trail.RemoveAll(t => Now - t.Time > 0.1);
        trail.Add((Now, cursor));
    }

    public void Release()
    {
        if (grab == null) return;
        grab = null;
        if (!dragged)
        {
            if (Asking) { Feed(); return; }
            if (Eating) return;
            hopped = Now;
            Say(Any(Pokes), 5, Sound.Squeak);
            return;
        }
        home = target = X;
        meal = Meal.None;
        (Falling, impact) = (true, 0);
        (drift, speed) = Fling();
        thrown = Math.Abs(drift) > 100 * Px;
        if (!thrown) return;
        flip = drift > 0;
        Make(Sound.Whoosh);
    }

    // Throw speed comes from the last 0.1 s of dragging, so holding still first means a plain drop.
    (double, double) Fling()
    {
        trail.RemoveAll(t => Now - t.Time > 0.1);
        if (trail.Count < 2) return (0, 0);
        var moved = trail[^1].Spot - trail[0].Spot;
        var time = Math.Max(trail[^1].Time - trail[0].Time, 0.02);
        return (Math.Clamp(moved.X / time, -900 * Px, 900 * Px), Math.Clamp(moved.Y / time, -900 * Px, 900 * Px));
    }

    public void Stroke(Point spot)
    {
        if (pointer is { } last) strokes += Math.Abs(spot.X - last.X) + Math.Abs(spot.Y - last.Y);
        pointer = spot;
        if (strokes < 60 * Px) return;
        (strokes, loved) = (0, Now);
        Say(Any(Pets), 5, Sound.Purr);
    }

    public void StopStroking() => (strokes, pointer) = (0, null);

    public Rect Area => workArea(X + W / 2, Y + H - Px);

    void Fall(double dt)
    {
        var floor = Area.Bottom - H;
        speed += 600 * Px * dt;
        Y += speed * dt;
        X += drift * dt;
        if (thrown) angle += drift * 0.35 * dt;
        double left = screens.Left - 12 * Px, right = screens.Right - W + 12 * Px, ceiling = screens.Top - H + 15 * Px;
        if (X < left || X > right)
        {
            (X, drift) = (Math.Clamp(X, left, right), drift * -0.6);
            Make(Sound.Boing);
        }
        if (Y < ceiling) (Y, speed) = (ceiling, Math.Abs(speed) * 0.4);
        if (Y < floor || speed < 0) return;
        Y = floor;
        impact = Math.Max(impact, speed);
        landed = Now;
        if (speed > 60 * Px) Make(Sound.Plop);
        speed *= -0.35;
        drift *= 0.4;
        if (speed <= -50 * Px) return;
        Falling = false;
        if (thrown)
        {
            // Settles onto whichever side is closest, carrying on from the angle it tumbled to.
            lying = Math.IEEERemainder(angle, 360);
            (fallen, restless) = (Now, random.Next(3) == 0 ? 1.3 : 0);
            Flopped?.Invoke();
        }
        (drift, angle, home, target) = (0, 0, X, X);
        if (arriving) Say(landingLine!, 4);
        else if (leaping) Say(Any(Gotcha));
        else if (thrown) Say(landingLine ?? Any(Thrown));
        else if (impact > 300 * Px) Say(Any(Bumps));
        if (!leaping && !arriving && (thrown || impact > 300 * Px)) dizzy = Now;
        leaping = thrown = arriving = false;
        landingLine = null;
    }

    // Solves for the launch speed that puts the critter on the cursor after `flight` seconds.
    void Leap(Point cursor)
    {
        var way = cursor - new Point(X + W / 2, Y + H - 7 * Px);
        var flight = 0.45 + way.Length / 4000;
        (drift, speed) = (way.X / flight, way.Y / flight - 300 * Px * flight);
        flip = way.X > 0;
        Falling = leaping = true;
        (impact, scaredAt) = (0, null);
        Make(Sound.Boing);
    }

    void Roam(double idle)
    {
        if (idle is > RoamAfter and <= SleepAfter)
        {
            if (!Roaming) (Roaming, walkAt, meal, traveling) = (true, Now, Meal.None, false);
            if (Math.Abs(target - X) > 1 || Now <= walkAt) return;
            var area = Area;
            target = Between(area.Left, Math.Max(area.Left, area.Right - W));
            walkAt = Now + Math.Abs(target - X) / (24 * Px) + Between(1, 4);
        }
        else if (Roaming)
        {
            Roaming = false;
            target = X;
            if (idle >= RoamAfter) return;
            scaredAt = Now;
            Say("!!!", 5, Sound.Gasp);
        }
    }

    public Pose Step(double now, double idle, Point cursor)
    {
        var dt = Math.Clamp(now - Now, 0, 0.05);
        Now = now;
        if (Falling) Fall(dt);
        var asleep = idle > SleepAfter;
        if (grab == null && !Falling && !GettingUp)
        {
            if (Role == Role.None && !Partying) Roam(idle);
            if (scaredAt is { } since && now - since > 0.5) Leap(cursor);
        }
        var calm = !asleep && grab == null && !Falling && !Roaming && scaredAt == null && Role == Role.None && !GettingUp && !Partying;
        if (Asking && now - mealAt > 25)
        {
            (meal, hungryAt) = (Meal.None, now + Between(3600, 5400));
            Say(Any(Maybe));
        }
        if (Eating && now - mealAt > 3.2)
        {
            (meal, loved) = (Meal.None, now);
            Say(Any(Yum));
        }
        if (traveling && Math.Abs(target - X) <= 1) (traveling, zooming, home) = (false, false, X);
        if (calm && meal == Meal.None && !traveling)
        {
            if (now > walkAt) (target, walkAt) = (Math.Max(Area.Left, home - Between(0, 40) * Px), now + Between(60, 180));
            if (now > peekAt)
            {
                peekAt = now + Between(600, 1200);
                WantsToPeek?.Invoke();
            }
            if (now > talkAt)
            {
                Say(Any(Lines));
                talkAt = now + Between(180, 420);
            }
        }
        var walking = !asleep && grab == null && !Falling && !GettingUp && scaredAt == null && Math.Abs(target - X) > 1;
        if (walking)
        {
            if (tripAt < 0) (tripFrom, tripAt) = (X, now);
            var step = Px * (zooming ? 95 : traveling ? 32 : Roaming || Role != Role.None ? 24 : 14) * dt;
            flip = target > X;
            X += Math.Clamp(target - X, -step, step);
        }
        else tripAt = -1;
        if (now > blinkAt + 0.15) blinkAt = now + Between(2, 6);
        double hop = now - hopped, love = now - loved;
        var free = calm && meal == Meal.None && !walking && !Busy && hop > 1 && love > 1.5;
        Free = free && now - quirkStart > QuirkLength && now - sayUntil > 0;
        if (free && now > hungryAt) AskForFood();
        else if (free && now > quirkAt)
        {
            quirkAt = now + Between(25, 70);
            if (random.Next(2) == 0) DoTrick();
            else
            {
                (quirk, quirkStart) = ((Quirk)random.Next(8), now);
                if (quirk == Quirk.Bubbles) Say("bloop", 3, Sound.Bubble);
                if (quirk == Quirk.Butterfly) Say("a friend!!", 3);
                if (quirk == Quirk.Hiccups) Say("hic!", 2.4, Sound.Hic);
                if (quirk == Quirk.Zoomies) Zoom();
                if (quirk == Quirk.Dance) Say("♪", 5, Sound.Twinkle);
                if (quirk == Quirk.Sneeze) Make(Sound.Puff);
            }
        }
        var quirking = calm && !walking && meal == Meal.None && now - quirkStart < QuirkLength;
        if (GettingUp) GetUpNoises(dt);
        var lively = Falling || GettingUp || Partying || Role == Role.Brawl || traveling || grab != null || scaredAt != null || now - landed < 0.3;
        Delay = lively ? 15 : walking || Eating || Role != Role.None || hop < 0.9 || love < 1.4 || quirking || now - dizzy < 1.6 || now - saidAt < 0.2 ? 33 : 100;
        return Pose(cursor, asleep, walking, quirking);
    }

    // The hop up starts 0.6 s before the end, and a failed first try 1.3 s before that.
    void GetUpNoises(double dt)
    {
        double left = 2.4 + restless - (Now - fallen), before = left + dt;
        if (before > 0.6 && left <= 0.6 || restless > 0 && before > 1.9 && left <= 1.9) Make(Sound.Boing);
        if (restless > 0 && before > 1.45 && left <= 1.45) { Make(Sound.Plop); landed = Now; }
        if (left <= dt) { landed = Now; Make(Sound.Pop); }
    }

    static double Snap(double value, double steps) => Math.Round(value * steps) / steps;

    Pose Pose(Point cursor, bool asleep, bool walking, bool quirking)
    {
        var now = Now;
        bool airborne = Falling || grab != null && dragged, crouch = scaredAt != null;
        double hop = (now - hopped) / 0.9, love = (now - loved) / 1.4, stars = (now - dizzy) / 1.6, act = now - quirkStart;
        var squash = Math.Max(0, 1 - (now - landed) / 0.22);
        double wide = 1 + 0.3 * squash, tall = 1 - 0.35 * squash, lift = 0, lean = 0;
        var gasp = airborne || crouch;
        var mood = airborne || crouch ? Mood.Scared : hop < 1 || love < 1 ? Mood.Happy : stars < 1 ? Mood.Dizzy : asleep || now > blinkAt || squash > 0.3 ? Mood.Closed : Mood.Open;
        var turned = flip;
        var fx = hop < 1 || love < 1 ? Fx.Hearts : stars < 1 && !airborne ? Fx.Stars : Fx.None;
        var phase = hop < 1 ? hop : love < 1 ? love : stars;

        if (crouch) (wide, tall, lean) = (1.2, 0.75, Math.Sin(now * 60) * 0.5);
        else if (airborne && squash == 0) (wide, tall) = (0.9, 1.15);
        else if (hop < 1)
        {
            var height = Math.Abs(Math.Sin(hop * 2 * Math.PI));
            (wide, tall, lift) = (1.12 - 0.24 * height, 0.85 + 0.3 * height, height * 5 * Px);
        }
        else if (squash == 0)
        {
            var puff = Snap(Math.Sin(now * (asleep ? 1.2 : 2.4)), 6) * 0.03;
            (wide, tall) = (1 - puff, 1 + puff);
        }
        if (quirking && !airborne && hop >= 1 && love >= 1)
        {
            switch (quirk)
            {
                case Quirk.Dance:
                    (lean, lift) = (Math.Sin(act * 9) * 1.6, Math.Abs(Math.Sin(act * 9)) * 6);
                    (mood, fx, phase) = (Mood.Happy, Fx.Notes, act / 2.4);
                    break;
                case Quirk.Bubbles:
                    (gasp, fx, phase) = (act % 1.2 < 0.6, Fx.Bubbles, act / 2.5 % 1);
                    break;
                case Quirk.Butterfly:
                    (fx, phase, mood) = (Fx.Butterfly, act / 5, Mood.Adore);
                    break;
                case Quirk.Hiccups:
                    var hic = Math.Max(0, Math.Sin(act % 0.8 / 0.25 * Math.PI)) * (act % 0.8 < 0.25 ? 1 : 0);
                    (lift, tall, gasp) = (hic * 9, 1 + 0.12 * hic, hic > 0.3);
                    break;
                case Quirk.Yawn:
                    var stretch = Math.Sin(Math.Min(1, act / 1.8) * Math.PI);
                    (wide, tall, mood, gasp) = (1 - 0.06 * stretch, 1 + 0.14 * stretch, Mood.Closed, stretch > 0.35);
                    break;
                case Quirk.Sneeze when act < 0.8:
                    (wide, tall, mood) = (0.95, 1 + act * 0.18, Mood.Closed);
                    break;
                case Quirk.Sneeze when act < 1.3:
                    if (text != "achoo!") Say("achoo!");
                    (wide, tall, mood, gasp) = (1.22, 0.75, Mood.Closed, true);
                    break;
                case Quirk.Trick:
                    var trick = Trick.Of(Name);
                    var ease = Math.Clamp(Math.Min(act, 2.4 - act) * 6, 0, 1);
                    if (!trick.Travels) (fx, phase) = (trick.Fx, act / 2.4);
                    if (trick.Act == Act.Hide) (wide, tall, mood) = (1 + 0.12 * ease, 1 - 0.55 * ease, Mood.Closed);
                    if (trick.Act == Act.Puff) (wide, tall, gasp, mood) = (1 + 0.08 * Math.Sin(act * 12) * ease, 1 + 0.1 * ease, ease > 0.5, Mood.Happy);
                    if (trick.Act == Act.Peck) (tall, lean, mood) = (1 - 0.22 * Math.Max(0, Math.Sin(act * 16)) * ease, 1.5 * Math.Max(0, Math.Sin(act * 16)) * (flip ? 1 : -1), Mood.Happy);
                    if (trick.Act == Act.Wobble)
                    {
                        var jelly = Math.Sin(act * 16) * (1 - act / 2.4);
                        (wide, tall, lean, mood) = (1 + 0.18 * jelly, 1 - 0.18 * jelly, jelly, Mood.Happy);
                    }
                    break;
                case Quirk.Twirl when act < 1.2:
                    wide = Math.Max(0.15, Math.Abs(Math.Cos(act / 1.2 * Math.PI * 4)));
                    (turned, mood) = (flip ^ Math.Cos(act / 1.2 * Math.PI * 4) < 0, Mood.Happy);
                    break;
            }
        }
        var tilt = 0.0;
        var stride = walking ? (int)(now * 7) % 4 : -1;
        if (walking)
        {
            var way = Trick.Of(Name);
            double gone = Math.Abs(X - tripFrom), left = Math.Abs(target - X), ease = Math.Min(1, Math.Min(gone, left) / (6 * Px));
            if (way.Act == Act.Hop)
            {
                var up = Math.Abs(Math.Sin((now - tripAt) * 8));
                (lift, wide, tall, stride) = (up * (traveling ? 30 : 14) * ease, 1.1 - 0.18 * up, 0.9 + 0.2 * up, -1);
            }
            else if (way.Act == Act.Fly)
            {
                (lift, stride) = ((24 + Math.Sin(now * 5) * 6) * ease, -1);
                wide = 1 + Math.Sin(now * 22) * 0.05;
            }
            else if (traveling && way.Act == Act.Slide) (tilt, stride) = ((flip ? 82 : -82) * ease, -1);
            else if (traveling && way.Act == Act.Roll) (tilt, stride) = (Math.Sign(target - tripFrom) * 720 * gone / Math.Max(1, gone + left), -1);
            else lift = (int)(now * 7) % 2 * Px;
            if (traveling)
            {
                mood = Mood.Happy;
                if (way.Fx != Fx.None) (fx, phase) = (way.Fx, (now - tripAt) / 2 % 1);
            }
        }
        if (GettingUp)
        {
            double since = now - fallen, left = 2.4 + restless - since;
            var side = lying < 0 ? -84.0 : 84.0;
            tilt = lying + (side - lying) * Math.Min(1, since / 0.18);
            (mood, fx, phase) = (Mood.Dizzy, Fx.Stars, since / 1.6 % 1);
            if (restless > 0 && left is <= 1.9 and > 1.45)
            {
                // Nearly makes it, then flops back.
                var push = Math.Sin((1.9 - left) / 0.45 * Math.PI);
                (tilt, lift, mood, fx) = (side * (1 - 0.6 * push), push * 16, Mood.Closed, Fx.None);
            }
            else if (left <= 0.6)
            {
                var up = 1 - left / 0.6;
                (tilt, lift, mood, fx) = (side * (1 - up * up * (3 - 2 * up)), Math.Sin(up * Math.PI) * 24, Mood.Closed, Fx.None);
            }
            else if (left <= 1.3 && since > 0.5) (tilt, mood, fx) = (side + Math.Sin(now * 16) * 9, Mood.Closed, Fx.None);
        }
        var look = cursor - new Point(X + W / 2, Y + H - 8 * Px);
        var reach = Math.Max(120, look.Length);
        var glance = new Point(Snap(look.X / reach * 0.6, 5), Snap(look.Y / reach * 0.5, 5));
        if (quirking && quirk == Quirk.Butterfly) glance = act < 3 ? new(Snap(Math.Cos(act * 2.4) * 0.6, 5), -0.4) : new(0, -0.5);
        if (Partying && !airborne)
        {
            // Everyone keeps the same beat as the song, with neighbors leaning opposite ways.
            var beat = (partyEnds - now) / 0.4 * Math.PI;
            var way = (int)(X / W) % 2 == 0 ? 1 : -1;
            (lift, lean, mood, fx, phase) = (Math.Abs(Math.Sin(beat)) * 14, Math.Sin(beat) * 2 * way, Mood.Happy, Fx.Notes, (partyEnds - now) / 3 % 1);
            (wide, tall) = (1.08 - 0.16 * Math.Abs(Math.Sin(beat)), 0.92 + 0.16 * Math.Abs(Math.Sin(beat)));
        }
        if (Role == Role.Cuddle && !walking) (mood, fx, phase, lean) = ((int)(now / 1.5) % 2 == 0 ? Mood.Closed : Mood.Adore, Fx.Hearts, now / 2 % 1, (flip ? 1.6 : -1.6) + Math.Sin(now * 3) * 0.4);
        if (!airborne && !walking && love >= 1)
        {
            if (Role == Role.Chat) glance = new(flip ? 0.6 : -0.6, 0);
            if (Role is Role.Stare or Role.Mad) (mood, glance) = (Role == Role.Stare ? Mood.Stare : Mood.Angry, new(flip ? 0.6 : -0.6, 0));
            if (Role == Role.Mad) lean = Math.Sin(now * 40) * 0.4;
            if (Role == Role.Brawl) (mood, fx, phase, lean, lift, wide) = (Mood.Angry, Fx.Cloud, (int)(now * 12) % 1000, Math.Sin(now * 33) * 3, Math.Abs(Math.Sin(now * 21)) * 14, 1);
        }
        var bowl = 0;
        if (Asking)
        {
            (bowl, turned, mood) = (1, false, Mood.Adore);
            lift = Math.Abs(Math.Sin(now * 5)) * 5;
        }
        if (Eating)
        {
            var bite = now - mealAt;
            (bowl, turned, mood) = (4 - (int)Math.Min(3, bite), false, Mood.Happy);
            (gasp, lean) = ((int)(bite * 7) % 2 == 0, -1.2 - Math.Sin(bite * 22) * 0.6);
        }

        var rush = Falling && speed > 90 * Px;
        var words = rush ? new string('a', Math.Min(12, 2 + (int)(speed / (60 * Px)))) + "!" : asleep ? new string('z', 1 + (int)now % 3)
            : Busy ? "thinking" + new string('.', 1 + (int)(now * 2) % 3) : Saying;
        var pop = rush || asleep || Busy ? 1 : Math.Min(1, 0.6 + (now - saidAt) * 3);
        return new(Name, thrown && Falling ? angle : tilt, turned, stride, wide, tall, airborne || crouch ? (int)(now * 14) % 4 : 0, rush, mood, gasp,
            lift, !asleep && (int)(now * 1.8) % 2 == 0, lean, glance.X, glance.Y, fx, fx == Fx.None ? 0 : phase, words, words == "" ? 1 : pop, !airborne, bowl);
    }
}

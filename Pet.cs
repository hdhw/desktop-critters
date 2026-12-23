namespace DesktopCritters;

public enum Mood { Open, Happy, Closed, Scared, Dizzy }
public enum Fx { None, Hearts, Notes, Stars }

// Everything the painter needs for one frame. Equal poses are only drawn once.
public readonly record struct Pose(string Name, double Angle, bool Flip, int Stride, double Wide, double Tall, int Flail, bool Rush, Mood Mood, bool Gasp,
    double Lift, bool Glow, double Lean, double LookX, double LookY, Fx Fx, double Phase, string Text, double Pop, bool Shadow);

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
    static readonly string[] Bumps = ["ow.", "nailed it", "10/10 landing", "gravity works"];

    enum Quirk { Dance, Yawn, Sneeze, Twirl }

    readonly Random random = new();
    readonly List<(double Time, Point Spot)> trail = [];
    double speed, drift, impact, angle, home, target, strokes;
    double landed = -9, hopped = -9, loved = -9, dizzy = -9, quirkStart = -9, saidAt = -9, sayUntil = -9;
    double blinkAt = 3, walkAt = 60, talkAt = 180, quirkAt = 20, peekAt;
    double? scaredAt;
    bool dragged, leaping, thrown, flip;
    Quirk quirk;
    string text = "";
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
    public bool Scared => scaredAt != null;
    public string Saying => Now < sayUntil ? text : "";
    public double Delay { get; private set; } = 15;
    public event Action? WantsToPeek;

    public void Start(double x, double y)
    {
        (X, Y) = (x, y);
        home = target = x;
        peekAt = Between(300, 600);
    }

    double Between(double low, double high) => low + random.NextDouble() * (high - low);
    string Any(string[] lines) => lines[random.Next(lines.Length)];

    public void Say(string line)
    {
        if (Quiet) return;
        (text, saidAt, sayUntil) = (line, Now, Now + 5);
    }

    public void Press(Point cursor)
    {
        trail.Clear();
        grab = (cursor, X, Y);
        dragged = Falling;
        Falling = Roaming = leaping = thrown = false;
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
            hopped = Now;
            Say(Any(Pokes));
            return;
        }
        home = target = X;
        (Falling, impact) = (true, 0);
        (drift, speed) = Fling();
        thrown = Math.Abs(drift) > 100 * Px;
        if (thrown) flip = drift > 0;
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
        Say(Any(Pets));
    }

    public void StopStroking() => (strokes, pointer) = (0, null);

    Rect Area => workArea(X + W / 2, Y + H - Px);

    void Fall(double dt)
    {
        var floor = Area.Bottom - H;
        speed += 600 * Px * dt;
        Y += speed * dt;
        X += drift * dt;
        if (thrown) angle += drift * 0.35 * dt;
        double left = screens.Left - 12 * Px, right = screens.Right - W + 12 * Px, ceiling = screens.Top - H + 15 * Px;
        if (X < left || X > right) (X, drift) = (Math.Clamp(X, left, right), drift * -0.6);
        if (Y < ceiling) (Y, speed) = (ceiling, Math.Abs(speed) * 0.4);
        if (Y < floor || speed < 0) return;
        Y = floor;
        impact = Math.Max(impact, speed);
        landed = Now;
        speed *= -0.35;
        drift *= 0.4;
        if (speed <= -50 * Px) return;
        Falling = false;
        (drift, angle, home, target) = (0, 0, X, X);
        if (leaping) Say(Any(Gotcha));
        else if (thrown) Say(Any(Thrown));
        else if (impact > 300 * Px) Say(Any(Bumps));
        if (!leaping && impact > 300 * Px) dizzy = Now;
        leaping = thrown = false;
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
    }

    void Roam(double idle)
    {
        if (idle is > RoamAfter and <= SleepAfter)
        {
            if (!Roaming) (Roaming, walkAt) = (true, Now);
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
            Say("!!!");
        }
    }

    public Pose Step(double now, double idle, Point cursor)
    {
        var dt = Math.Clamp(now - Now, 0, 0.05);
        Now = now;
        if (Falling) Fall(dt);
        var asleep = idle > SleepAfter;
        if (grab == null && !Falling)
        {
            Roam(idle);
            if (scaredAt is { } since && now - since > 0.5) Leap(cursor);
        }
        var calm = !asleep && grab == null && !Falling && !Roaming && scaredAt == null;
        if (calm)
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
        var walking = !asleep && grab == null && !Falling && scaredAt == null && Math.Abs(target - X) > 1;
        if (walking)
        {
            var step = Px * (Roaming ? 24 : 14) * dt;
            flip = target > X;
            X += Math.Clamp(target - X, -step, step);
        }
        if (now > blinkAt + 0.15) blinkAt = now + Between(2, 6);
        double hop = now - hopped, love = now - loved;
        if (calm && !walking && !Busy && hop > 1 && love > 1.5 && now > quirkAt)
        {
            (quirk, quirkStart, quirkAt) = ((Quirk)random.Next(4), now, now + Between(25, 70));
            if (quirk == Quirk.Dance) Say("♪");
        }
        var quirking = calm && !walking && now - quirkStart < 2.4;
        var lively = Falling || grab != null || scaredAt != null || now - landed < 0.3;
        Delay = lively ? 15 : walking || hop < 0.9 || love < 1.4 || quirking || now - dizzy < 1.6 || now - saidAt < 0.2 ? 33 : 100;
        return Pose(cursor, asleep, walking, quirking);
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
                case Quirk.Twirl when act < 1.2:
                    wide = Math.Max(0.15, Math.Abs(Math.Cos(act / 1.2 * Math.PI * 4)));
                    (turned, mood) = (flip ^ Math.Cos(act / 1.2 * Math.PI * 4) < 0, Mood.Happy);
                    break;
            }
        }
        if (walking) lift = (int)(now * 7) % 2 * Px;

        var rush = Falling && speed > 90 * Px;
        var words = rush ? new string('a', Math.Min(12, 2 + (int)(speed / (60 * Px)))) + "!" : asleep ? new string('z', 1 + (int)now % 3)
            : Busy ? "thinking" + new string('.', 1 + (int)(now * 2) % 3) : Saying;
        var pop = rush || asleep || Busy ? 1 : Math.Min(1, 0.6 + (now - saidAt) * 3);
        var look = cursor - new Point(X + W / 2, Y + H - 8 * Px);
        var reach = Math.Max(120, look.Length);
        return new(Name, thrown && Falling ? angle : 0, turned, walking ? (int)(now * 7) % 4 : -1, wide, tall, airborne || crouch ? (int)(now * 14) % 4 : 0, rush, mood, gasp,
            lift, !asleep && (int)(now * 1.8) % 2 == 0, lean, Snap(look.X / reach * 0.6, 5), Snap(look.Y / reach * 0.5, 5), fx, fx == Fx.None ? 0 : phase, words, words == "" ? 1 : pop, !airborne);
    }
}

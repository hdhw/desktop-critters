namespace DesktopCritters;

public enum Act { Hop, Fly, Slide, Roll, Hide, Puff, Peck, Wobble }

// What each critter does best, and what it likes to eat. Hoppers and flyers also get around that way.
public sealed record Trick(Act Act, string Line, string Food, Color Snack, Fx Fx = Fx.None)
{
    public bool Travels => Act is Act.Hop or Act.Fly or Act.Slide or Act.Roll;

    static Trick Make(Act act, string line, string food, string color, Fx fx = Fx.None) => new(act, line, food, (Color)ColorConverter.ConvertFromString(color), fx);

    static readonly Trick Custom = Make(Act.Wobble, "wiggle wiggle", "snacks", "#ffb35c", Fx.Sparkles);

    static readonly Dictionary<string, Trick> Known = new()
    {
        ["Bit"] = Make(Act.Hop, "pounce!!", "fishies", "#8fc7e8"),
        ["Sprig"] = Make(Act.Wobble, "growing...", "plant food", "#7fdc8a", Fx.Sparkles),
        ["Crumb"] = Make(Act.Hop, "*pops up*", "butter", "#ffe45c"),
        ["Lampy"] = Make(Act.Fly, "ooh, a light", "nectar", "#fff27a", Fx.Sparkles),
        ["Dot"] = Make(Act.Hide, "nobody home", "lettuce", "#8fdc7a"),
        ["Plip"] = Make(Act.Puff, "splish splash", "ice cubes", "#c9efff", Fx.Drops),
        ["Truffle"] = Make(Act.Puff, "*spores*", "moss", "#8fc766", Fx.Sparkles),
        ["Nimbus"] = Make(Act.Fly, "chance of rain", "fog", "#dbe8ff", Fx.Drops),
        ["Bun"] = Make(Act.Hop, "hop hop hop", "carrots", "#ff9d4d"),
        ["Nugget"] = Make(Act.Peck, "peck peck", "corn", "#ffd24d"),
        ["Boba"] = Make(Act.Wobble, "shake well", "pearls", "#5b3a2e"),
        ["Lily"] = Make(Act.Hop, "ribbit", "berries", "#c86bd1"),
        ["Bizz"] = Make(Act.Fly, "bzzzzz", "honey", "#ffb52e"),
        ["Prickle"] = Make(Act.Wobble, "free hugs?", "sunshine", "#ffe45c", Fx.Sparkles),
        ["Boop"] = Make(Act.Fly, "ooOOoo", "marshmallows", "#ffffff"),
        ["Scoop"] = Make(Act.Wobble, "so melty", "sprinkles", "#ff8fbd"),
        ["Ember"] = Make(Act.Puff, "toasty!", "twigs", "#a87048", Fx.Flames),
        ["Inky"] = Make(Act.Puff, "*ink*", "shrimp", "#ff9a8a", Fx.Ink),
        ["Comet"] = Make(Act.Fly, "make a wish", "stardust", "#ffec94", Fx.Sparkles),
        ["Mallow"] = Make(Act.Wobble, "squishy", "cocoa", "#8a5a44"),
        ["Gourdy"] = Make(Act.Roll, "rolling!", "pumpkin seeds", "#fff1c9"),
        ["Avo"] = Make(Act.Roll, "avo-roll-o", "toast bits", "#d99a52"),
        ["Waddle"] = Make(Act.Slide, "belly slide!", "fishies", "#8fc7e8"),
        ["Rusty"] = Make(Act.Hop, "pounce!!", "blueberries", "#6b7fe0"),
        ["Mooni"] = Make(Act.Fly, "moonrise", "cheese", "#ffdf6b", Fx.Sparkles),
        ["Maki"] = Make(Act.Roll, "sushi roll!", "rice", "#ffffff"),
        ["Orbit"] = Make(Act.Fly, "in orbit", "space rocks", "#a99fc0", Fx.Sparkles),
        ["Shelly"] = Make(Act.Hide, "nobody home", "strawberries", "#f0577c"),
        ["Sprinkle"] = Make(Act.Roll, "wheeeel", "icing", "#8fd6ff"),
        ["Cinder"] = Make(Act.Puff, "rawr!!", "hot peppers", "#e8452e", Fx.Flames),
        ["Bao"] = Make(Act.Roll, "bamboo roll!", "bamboo", "#8fc766"),
        ["Axie"] = Make(Act.Wobble, "blub blub", "shrimpies", "#ff9a8a", Fx.Bubbles),
        ["Moo"] = Make(Act.Wobble, "moooo", "clover", "#7fdc8a", Fx.Notes),
        ["Hamlet"] = Make(Act.Roll, "mud time!!", "truffles", "#7a5a4a"),
        ["Koko"] = Make(Act.Hide, "five more minutes", "leaves", "#8fc766"),
        ["Hoot"] = Make(Act.Fly, "hoo's there", "popcorn", "#fff1c9"),
        ["Flan"] = Make(Act.Wobble, "jiggle jiggle", "caramel", "#c9752f", Fx.Sparkles),
        ["Chai"] = Make(Act.Puff, "*sips self*", "biscuits", "#d99a52"),
        ["Baa"] = Make(Act.Hop, "boing baa", "daisies", "#ffe45c"),
        ["Jello"] = Make(Act.Fly, "floaty...", "plankton", "#8fdc9a", Fx.Bubbles),
        ["Frosty"] = Make(Act.Slide, "brrr-illiant", "snow cones", "#8fd6ff"),
        ["Melon"] = Make(Act.Roll, "juicy roll", "sugar water", "#c9efff"),
    };

    public static bool Has(string name) => Known.ContainsKey(name);
    public static Trick Of(string name) => Known.GetValueOrDefault(name, Custom);
}

namespace DesktopCritters;

public enum Tier { Enemies, Rivals, Frenemies, Friends, Besties }

// How each pair feels about each other, from -100 to 100. A new pair starts with a random first impression.
public sealed class Bonds(Dictionary<string, int> scores, Action save)
{
    static string Key(string a, string b) => string.CompareOrdinal(a, b) < 0 ? $"{a}|{b}" : $"{b}|{a}";

    int Score(string a, string b)
    {
        if (scores.TryGetValue(Key(a, b), out var score)) return score;
        scores[Key(a, b)] = score = Random.Shared.Next(-45, 46);
        save();
        return score;
    }

    public Tier Of(string a, string b) => Score(a, b) switch
    {
        <= -50 => Tier.Enemies,
        <= -15 => Tier.Rivals,
        < 15 => Tier.Frenemies,
        < 50 => Tier.Friends,
        _ => Tier.Besties,
    };

    // Answers the new status when the change was big enough to earn one.
    public Tier? Change(string a, string b, int amount)
    {
        var before = Of(a, b);
        scores[Key(a, b)] = Math.Clamp(Score(a, b) + amount, -100, 100);
        save();
        var after = Of(a, b);
        return after == before ? null : after;
    }

    public string Summary(string name, IEnumerable<string> others)
    {
        var groups = others.Where(o => o != name).GroupBy(o => Of(name, o)).OrderByDescending(g => g.Key);
        var text = string.Join("  •  ", groups.Select(g => $"{g.Key.ToString().ToLowerInvariant()} with {string.Join(", ", g)}"));
        return text == "" ? $"{name} has nobody to talk to :(" : $"{name} is {text}";
    }
}

// A conversation Fo wrote for one particular pair.
public sealed record Topic(string A, string B, Chat Chat);

// A short conversation. Lines alternate between the two critters; {a} and {b} are their names, {food} is the first one's favorite.
public sealed record Chat(int Feeling, params string[] Lines)
{
    public static readonly Dictionary<Tier, Chat[]> All = new()
    {
        [Tier.Enemies] =
        [
            new(-4, "ew. {b}.", "ew. {a}."),
            new(-4, "this side is mine", "says who??", "says ME"),
            new(-3, "i saw u trip", "NO U DIDN'T"),
            new(-3, "ur pixels r crooked", "at least i have style"),
            new(12, "truce?", "...for how long", "5 minutes", "deal."),
            new(12, "i have extra {food}", "...is it poisoned", "no", "...thanks"),
        ],
        [Tier.Rivals] =
        [
            new(-3, "i jump higher", "do not", "do too"),
            new(-3, "i'm the favorite", "u wish"),
            new(-2, "nice face", "thanks", "i was joking"),
            new(5, "race u to the corner", "u'd lose", "...probably"),
            new(6, "ur kinda strong", "u too. whatever."),
            new(6, "that throw was cool", "u saw that??", "maybe"),
        ],
        [Tier.Frenemies] =
        [
            new(5, "hi {b}", "hi {a}", "ok bye"),
            new(5, "do u like {food}?", "never tried it", "WHAT"),
            new(6, "what's a taskbar", "the floor, i think", "whoa"),
            new(6, "do u ever blink", "sometimes", "same"),
            new(-4, "u stepped on my foot", "u have feet?"),
            new(-4, "did u eat my {food}", "define eat"),
        ],
        [Tier.Friends] =
        [
            new(5, "heyyy {b}!!", "{a}!! hiii"),
            new(5, "want some {food}?", "omg yes", "it's imaginary", "still yes"),
            new(5, "the cursor is watching", "act natural", "*acts natural*"),
            new(6, "u look cute today", "no U", "no U!!"),
            new(5, "how many tabs is that", "i lost count", "same"),
            new(-3, "u snore btw", "i do NOT"),
        ],
        [Tier.Besties] =
        [
            new(4, "BESTIE!!", "BESTIE!!!!"),
            new(4, "i saved u {food}", "ur the best <3"),
            new(4, "if i get thrown...", "i'll catch u", "u have no arms", "i'll TRY"),
            new(4, "same corner forever?", "forever <3"),
            new(4, "who do we hate today", "nobody!", "aw ok"),
            new(3, "guess what", "what", "ur my favorite"),
        ],
    };
}

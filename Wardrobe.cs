namespace DesktopCritters;

public enum Slot { Head, Face, Neck }

// Things to wear, one per slot. Head and neck items are drawn whole, face items once over each eye.
public sealed record Item(string Name, Slot Slot, params string[] Art)
{
    static readonly Dictionary<char, Brush> Inks = "R#ff5a6e W#ffffff G#ffd24d P#ff8fc4 B#5b7be0 V#8a63d2 K#2b2a55 N#6fc97f S#c9d6f0"
        .Split(' ').ToDictionary(c => c[0], c => { var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c[1..])); brush.Freeze(); return (Brush)brush; });

    public static readonly Item[] All =
    [
        new("Santa hat", Slot.Head, "......WW..", "...RRRWW..", "..RRRRR...", ".RRRRRRR..", "WWWWWWWWWW"),
        new("Crown", Slot.Head, "G..GG..G", "GG.GG.GG", "GRGBBGRG", "GGGGGGGG"),
        new("Party hat", Slot.Head, "...WW...", "...PP...", "..GPPG..", "..BBBB..", ".PPGGPP."),
        new("Wizard hat", Slot.Head, ".....VV...", "....VVV...", "...VVGVV..", "..VVVVVV..", "VVVVVVVVVV"),
        new("Top hat", Slot.Head, "..KKKKKK..", "..KKKKKK..", "..RRRRRR..", "KKKKKKKKKK"),
        new("Beanie", Slot.Head, "....WW....", "...BBBB...", "..BBBBBB..", ".SSSSSSSS."),
        new("Chef hat", Slot.Head, ".SSSSSSSS.", "SWWWWWWWWS", ".SWWWWWWS.", "..SSSSSS.."),
        new("Big bow", Slot.Head, "PP....PP", "PPPRRPPP", "PPPRRPPP", "PP....PP"),
        new("Flowers", Slot.Head, ".PP.WW.BB.", "PGPWGGWBGB", "NNNNNNNNNN"),
        new("Halo", Slot.Head, "..GGGGGG..", ".G......G.", "..GGGGGG..", "..........", ".........."),
        new("Shades", Slot.Face, "KKKK", "KWKK", "KKKK"),
        new("Specs", Slot.Face, ".GGG.", "G...G", "G...G", "G...G", ".GGG."),
        new("Hearts", Slot.Face, "RR.RR", "RWRRR", ".RRR.", "..R.."),
        new("Bow tie", Slot.Neck, "RR..RR", "RRGGRR", "RR..RR"),
        new("Scarf", Slot.Neck, "NNNNNNNNNNNN", "WNNWNNWNNWNN", "........NNN.", "........WNN."),
        new("Bell", Slot.Neck, "RRRRRRRRRR", "....GG....", "....GG...."),
    ];

    public static IEnumerable<Item> Worn(string? outfit) => string.IsNullOrEmpty(outfit) ? [] : All.Where(item => outfit.Split(',').Contains(item.Name));

    // Putting something on takes off whatever was in the same place.
    public static string Change(string? outfit, Item item, bool on) => string.Join(',', Worn(outfit).Where(w => w.Slot != item.Slot).Concat(on ? [item] : []).Select(w => w.Name));

    // Draws the art centered on x, with its top at y.
    public void Draw(Action<double, double, double, double, Brush> block, double x, double y)
    {
        // A dark edge behind hats and neckwear keeps pale ones readable on pale critters.
        foreach (var edge in Slot == Slot.Face ? new[] { false } : [true, false])
            for (var row = 0; row < Art.Length; row++)
                for (var c = 0; c < Art[row].Length; c++)
                {
                    if (!Inks.TryGetValue(Art[row][c], out var ink)) continue;
                    double left = x - Art[row].Length / 2.0 + c;
                    if (edge) block(left - 0.4, y + row - 0.4, 1.8, 1.8, Inks['K']);
                    else block(left, y + row, 1.06, 1.06, ink);
                }
    }
}

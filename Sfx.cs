using System.Media;

namespace DesktopCritters;

public enum Sound { Talk, Squeak, Whoosh, Plop, Boing, Purr, Munch, Gasp, Bonk, Pop, Twinkle, Flutter, Puff, Bubble, Hic, Song, Laugh, Clap, Jingle }

// Every noise is made from scratch here, so there are no audio files to ship.
public static class Sfx
{
    const int Rate = 22050;
    static SoundPlayer? player;

    // shortcut: a new noise cuts off the last one, switch to a mixer if overlapping noises are ever needed.
    public static void Play(Sound sound, string name, string words)
    {
        player = new SoundPlayer(new MemoryStream(Wave(sound, name, words)));
        player.Play();
    }

    public static byte[] Wave(Sound sound, string name, string words)
    {
        // Each critter gets its own voice, the same one every time.
        var voice = 420 + name.Sum(c => c * 7) % 420;
        var samples = new double[(int)(Rate * (sound == Sound.Song ? 6.4 : sound >= Sound.Laugh ? 2 : 0.95))];
        var used = 0;

        void Note(double at, double seconds, double from, double to, double gain = 0.12, double hiss = 0)
        {
            int start = (int)(at * Rate), length = (int)(seconds * Rate);
            double turn = 0, soft = 0;
            for (var i = 0; i < length && start + i < samples.Length; i++)
            {
                var part = (double)i / length;
                turn += Math.Tau * (from + (to - from) * part) / Rate;
                soft += (Random.Shared.NextDouble() * 2 - 1 - soft) * 0.35;
                var tone = Math.Sin(turn) + Math.Sin(turn * 3) / 5;
                samples[start + i] += (tone * (1 - hiss) + soft * 2 * hiss) * gain * Math.Min(1, i / 60.0) * (1 - part);
                used = Math.Max(used, start + i + 1);
            }
        }

        switch (sound)
        {
            case Sound.Talk:
                var spoken = words.Where(char.IsLetterOrDigit).Where((_, i) => i % 3 == 0).Take(10).ToArray();
                for (var i = 0; i < spoken.Length; i++) Note(i * 0.075, 0.07, voice + spoken[i] * 31 % 160, voice + spoken[i] * 17 % 160, 0.08);
                break;
            case Sound.Squeak: Note(0, 0.09, voice * 1.6, voice * 2.6); Note(0.09, 0.08, voice * 2.6, voice * 2); break;
            case Sound.Whoosh: Note(0, 0.4, 300, 900, 0.16, 0.95); break;
            case Sound.Plop: Note(0, 0.14, 260, 80, 0.2); break;
            case Sound.Boing: Note(0, 0.12, 200, 520, 0.14); Note(0.1, 0.12, 420, 640, 0.09); break;
            case Sound.Purr: for (var i = 0; i < 20; i++) Note(i * 0.045, 0.04, 95, 80, 0.2, 0.25); break;
            case Sound.Munch: for (var i = 0; i < 4; i++) { Note(i * 0.22, 0.07, 240, 120, 0.2, 0.7); Note(i * 0.22 + 0.08, 0.05, 180, 100, 0.16, 0.5); } break;
            case Sound.Gasp: Note(0, 0.1, voice, voice * 3); Note(0.12, 0.2, voice * 3, voice * 2.4); break;
            case Sound.Bonk: Note(0, 0.1, 900, 250, 0.16); Note(0, 0.16, 160, 60, 0.2, 0.5); break;
            case Sound.Pop: Note(0, 0.06, 300, 1100); break;
            case Sound.Twinkle: for (var i = 0; i < 4; i++) Note(i * 0.09, 0.2, 784 * Math.Pow(2, i * 4 / 12.0), 784 * Math.Pow(2, i * 4 / 12.0), 0.07); break;
            case Sound.Flutter: for (var i = 0; i < 9; i++) Note(i * 0.06, 0.055, 240 + i * 25, 330 + i * 25, 0.1, 0.3); break;
            case Sound.Bubble: for (var i = 0; i < 4; i++) Note(i * 0.16, 0.07, 380 + i * 90, 800 + i * 120, 0.09); break;
            case Sound.Hic: Note(0, 0.07, voice * 1.2, voice * 2.4); break;
            case Sound.Song:
                // A little party tune in steps of a pentatonic scale, with a beat under it.
                int[] tune = [0, 4, 7, 4, 9, 7, 4, 2, 0, 4, 7, 12, 9, 7, 4, 0];
                for (var i = 0; i < 32; i++)
                {
                    var pitch = 523 * Math.Pow(2, tune[i % 16] / 12.0);
                    Note(i * 0.2, 0.18, pitch, pitch, 0.08);
                    if (i % 2 == 0) Note(i * 0.2, 0.09, 150, 60, 0.13);
                }
                break;
            case Sound.Laugh:
                // Five little voices going "ha ha ha", each at its own speed.
                for (var who = 0; who < 5; who++)
                    for (var i = 0; i < 7; i++) Note(who * 0.05 + i * (0.17 + who * 0.013), 0.1, 330 + who * 95 - i * 9, 270 + who * 80 - i * 9, 0.045, 0.3);
                break;
            case Sound.Clap: for (var i = 0; i < 70; i++) Note(Random.Shared.NextDouble() * 1.8, 0.03, 900, 500, 0.07, 0.95); break;
            case Sound.Jingle:
                int[] steps = [0, 4, 7, 12, 7, 12, 16];
                for (var i = 0; i < steps.Length; i++) Note(i * 0.16, i == 6 ? 0.7 : 0.15, 392 * Math.Pow(2, steps[i] / 12.0), 392 * Math.Pow(2, steps[i] / 12.0), 0.1);
                break;
            case Sound.Puff: Note(0, 0.3, 200, 90, 0.18, 0.9); break;
        }

        var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write("RIFF"u8); writer.Write(36 + used * 2); writer.Write("WAVEfmt "u8);
        writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2); writer.Write((short)2); writer.Write((short)16);
        writer.Write("data"u8); writer.Write(used * 2);
        for (var i = 0; i < used; i++) writer.Write((short)(Math.Clamp(samples[i], -1, 1) * short.MaxValue));
        return file.ToArray();
    }
}

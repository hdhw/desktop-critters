using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Panel;

public static class Cutout
{
    const int MaxSize = 400, Tolerance = 48;

    public static void Save(string source, string target)
    {
        BitmapSource image;
        using (var file = File.OpenRead(source))
            image = BitmapFrame.Create(file, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var scale = (double)MaxSize / Math.Max(image.PixelWidth, image.PixelHeight);
        if (scale < 1) image = new TransformedBitmap(image, new ScaleTransform(scale, scale));
        image = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        int width = image.PixelWidth, height = image.PixelHeight;
        var pixels = new byte[width * height * 4];
        image.CopyPixels(pixels, width * 4, 0);

        var border = Enumerable.Range(0, width * height).Where(i => i % width == 0 || i % width == width - 1 || i < width || i >= width * (height - 1)).ToArray();
        if (border.All(i => pixels[i * 4 + 3] >= 128)) Clear(pixels, width, height, border);

        int left = width, top = height, right = -1, bottom = -1;
        for (var i = 0; i < width * height; i++)
        {
            var solid = pixels[i * 4 + 3] >= 128;
            pixels[i * 4 + 3] = (byte)(solid ? 255 : 0);
            if (!solid) continue;
            left = Math.Min(left, i % width); right = Math.Max(right, i % width);
            top = Math.Min(top, i / width); bottom = Math.Max(bottom, i / width);
        }
        if (right < 0) throw new InvalidDataException("There was nothing left after cutting the background.");

        var result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(new CroppedBitmap(result, new Int32Rect(left, top, right - left + 1, bottom - top + 1))));
        using var output = new FileStream(target, FileMode.CreateNew);
        encoder.Save(output);
    }

    // Flood-fills inward from the edges, so matching colors inside the character, like white eyes, stay.
    static void Clear(byte[] pixels, int width, int height, int[] border)
    {
        var common = border.GroupBy(i => (pixels[i * 4] >> 4, pixels[i * 4 + 1] >> 4, pixels[i * 4 + 2] >> 4)).MaxBy(g => g.Count())!.First() * 4;
        byte b = pixels[common], g = pixels[common + 1], r = pixels[common + 2];
        bool Matches(int i) => Math.Abs(pixels[i * 4] - b) < Tolerance && Math.Abs(pixels[i * 4 + 1] - g) < Tolerance && Math.Abs(pixels[i * 4 + 2] - r) < Tolerance;

        // A busy border means a photo with no plain background, so leave it whole.
        if (border.Count(Matches) < border.Length / 2) return;
        var todo = new Stack<int>(border);
        while (todo.TryPop(out var i))
        {
            if (pixels[i * 4 + 3] == 0 || !Matches(i)) continue;
            pixels[i * 4 + 3] = 0;
            if (i % width > 0) todo.Push(i - 1);
            if (i % width < width - 1) todo.Push(i + 1);
            if (i >= width) todo.Push(i - width);
            if (i < width * (height - 1)) todo.Push(i + width);
        }
    }
}

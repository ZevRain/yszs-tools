using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace YszsTools.Services;

public static class ImageProcessor
{
    public const int TargetSize = 128;

    public static string? ProcessAndSave(string sourcePath)
    {
        var processed = Process(sourcePath);
        return processed is null ? null : RecipeImageStore.SavePng(processed);
    }

    public static BitmapSource? Process(string sourcePath)
    {
        try
        {
            var decoder = BitmapDecoder.Create(
                new Uri(sourcePath, UriKind.Absolute),
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0)
                return null;

            var source = new FormatConvertedBitmap(
                decoder.Frames[0],
                PixelFormats.Bgra32,
                null,
                0);

            var width = source.PixelWidth;
            var height = source.PixelHeight;
            if (width <= 0 || height <= 0)
                return null;

            var stride = width * 4;
            var pixels = new byte[stride * height];
            source.CopyPixels(pixels, stride, 0);

            RemoveSolidBackground(pixels, width, height, stride);
            var bounds = FindOpaqueBounds(pixels, width, height, stride);
            if (bounds.IsEmpty)
                return null;

            var cropped = new CroppedBitmap(
                BitmapSource.Create(
                    width,
                    height,
                    96,
                    96,
                    PixelFormats.Bgra32,
                    null,
                    pixels,
                    stride),
                bounds);

            return CenterAndResize(cropped, TargetSize);
        }
        catch
        {
            return null;
        }
    }

    private static void RemoveSolidBackground(byte[] pixels, int width, int height, int stride)
    {
        var transparentBorder = 0;
        var borderTotal = 0;
        for (var x = 0; x < width; x++)
        {
            borderTotal += 2;
            if (pixels[3] < 16)
                transparentBorder++;
            if (pixels[(height - 1) * stride + x * 4 + 3] < 16)
                transparentBorder++;
        }

        for (var y = 1; y < height - 1; y++)
        {
            borderTotal += 2;
            if (pixels[y * stride + 3] < 16)
                transparentBorder++;
            if (pixels[y * stride + (width - 1) * 4 + 3] < 16)
                transparentBorder++;
        }

        if (borderTotal == 0 || transparentBorder > borderTotal * 0.08)
            return;

        var background = FindDominantBorderColor(pixels, width, height, stride);
        const int toleranceSquared = 48 * 48;
        var pixelCount = width * height;
        var removed = new bool[pixelCount];
        var queue = new Queue<int>();

        void TrySeed(int x, int y)
        {
            var index = y * width + x;
            if (removed[index] || !IsBackgroundLike(pixels, index * 4, background, toleranceSquared))
                return;

            removed[index] = true;
            queue.Enqueue(index);
        }

        for (var x = 0; x < width; x++)
        {
            TrySeed(x, 0);
            TrySeed(x, height - 1);
        }

        for (var y = 0; y < height; y++)
        {
            TrySeed(0, y);
            TrySeed(width - 1, y);
        }

        while (queue.Count > 0)
        {
            var index = queue.Dequeue();
            var x = index % width;
            var y = index / width;

            if (x > 0)
                TrySeed(x - 1, y);
            if (x + 1 < width)
                TrySeed(x + 1, y);
            if (y > 0)
                TrySeed(x, y - 1);
            if (y + 1 < height)
                TrySeed(x, y + 1);
        }

        var removedCount = 0;
        for (var i = 0; i < pixelCount; i++)
        {
            if (!removed[i])
                continue;

            pixels[i * 4 + 3] = 0;
            removedCount++;
        }

        if (removedCount > pixelCount * 0.995)
        {
            // The image was essentially one flat color; keep it instead of outputting an empty icon.
            for (var i = 0; i < pixelCount; i++)
                pixels[i * 4 + 3] = 255;
            return;
        }

        // Soften one-pixel anti-aliased fringes next to removed background.
        for (var y = 1; y < height - 1; y++)
        {
            for (var x = 1; x < width - 1; x++)
            {
                var index = y * width + x;
                if (removed[index])
                    continue;

                if (!HasRemovedNeighbor(removed, width, height, x, y))
                    continue;

                var distance = ColorDistanceSquared(pixels, index * 4, background);
                if (distance >= toleranceSquared * 3)
                    continue;

                var amount = Math.Clamp(
                    (distance - toleranceSquared) / (double)(toleranceSquared * 2),
                    0,
                    1);
                pixels[index * 4 + 3] = (byte)Math.Round(pixels[index * 4 + 3] * amount);
            }
        }
    }

    private static (byte R, byte G, byte B) FindDominantBorderColor(
        byte[] pixels,
        int width,
        int height,
        int stride)
    {
        var counts = new Dictionary<int, (int Count, long R, long G, long B)>();
        void Add(int offset)
        {
            if (pixels[offset + 3] < 16)
                return;

            var r = pixels[offset + 2];
            var g = pixels[offset + 1];
            var b = pixels[offset];
            var key = ((r >> 4) << 8) | ((g >> 4) << 4) | (b >> 4);
            counts.TryGetValue(key, out var current);
            counts[key] = (current.Count + 1, current.R + r, current.G + g, current.B + b);
        }

        for (var x = 0; x < width; x++)
        {
            Add(x * 4);
            Add((height - 1) * stride + x * 4);
        }

        for (var y = 1; y < height - 1; y++)
        {
            Add(y * stride);
            Add(y * stride + (width - 1) * 4);
        }

        var dominant = counts.Values
            .OrderByDescending(value => value.Count)
            .FirstOrDefault();
        if (dominant.Count == 0)
            return (255, 255, 255);

        return (
            (byte)(dominant.R / dominant.Count),
            (byte)(dominant.G / dominant.Count),
            (byte)(dominant.B / dominant.Count));
    }

    private static bool IsBackgroundLike(
        byte[] pixels,
        int offset,
        (byte R, byte G, byte B) background,
        int toleranceSquared)
    {
        if (pixels[offset + 3] < 16)
            return true;

        return ColorDistanceSquared(pixels, offset, background) <= toleranceSquared;
    }

    private static int ColorDistanceSquared(
        byte[] pixels,
        int offset,
        (byte R, byte G, byte B) background)
    {
        var b = pixels[offset] - background.B;
        var g = pixels[offset + 1] - background.G;
        var r = pixels[offset + 2] - background.R;
        return r * r + g * g + b * b;
    }

    private static bool HasRemovedNeighbor(bool[] removed, int width, int height, int x, int y)
    {
        return (x > 0 && removed[y * width + x - 1]) ||
               (x + 1 < width && removed[y * width + x + 1]) ||
               (y > 0 && removed[(y - 1) * width + x]) ||
               (y + 1 < height && removed[(y + 1) * width + x]);
    }

    private static Int32Rect FindOpaqueBounds(byte[] pixels, int width, int height, int stride)
    {
        var minX = width;
        var minY = height;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (pixels[y * stride + x * 4 + 3] <= 8)
                    continue;

                if (x < minX)
                    minX = x;
                if (x > maxX)
                    maxX = x;
                if (y < minY)
                    minY = y;
                if (y > maxY)
                    maxY = y;
            }
        }

        return maxX < minX || maxY < minY
            ? Int32Rect.Empty
            : new Int32Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static BitmapSource CenterAndResize(BitmapSource source, int targetSize)
    {
        const double padding = 4;
        var available = targetSize - padding * 2;
        var scale = Math.Min(available / source.PixelWidth, available / source.PixelHeight);
        var drawWidth = Math.Max(1, source.PixelWidth * scale);
        var drawHeight = Math.Max(1, source.PixelHeight * scale);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(
                source,
                new Rect(
                    (targetSize - drawWidth) / 2,
                    (targetSize - drawHeight) / 2,
                    drawWidth,
                    drawHeight));
        }

        var result = new RenderTargetBitmap(
            targetSize,
            targetSize,
            96,
            96,
            PixelFormats.Pbgra32);
        result.Render(visual);
        result.Freeze();
        return result;
    }
}

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using WinRT;

namespace PoeHelper.Infrastructure.Recognition;

// BGRA, 4 bytes per pixel, no row padding.
public sealed class BgraImage(int width, int height, byte[] pixels)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public byte[] Pixels { get; } = pixels;

    public static async Task<BgraImage> LoadAsync(string path)
    {
        await using var file = File.OpenRead(path);
        using var stream = file.AsRandomAccessStream();
        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
        var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        bitmap.CopyToBuffer(pixels.AsBuffer());
        return new BgraImage(bitmap.PixelWidth, bitmap.PixelHeight, pixels);
    }

    // Copies only the roi, clipped to the frame, without copying the whole 4K frame first.
    public static unsafe BgraImage FromSoftwareBitmap(SoftwareBitmap bitmap, ScreenRect roi)
    {
        if (bitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8)
            throw new NotSupportedException($"Expected BGRA8, got {bitmap.BitmapPixelFormat}");
        var r = roi.Intersect(new ScreenRect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight));
        if (r.Width <= 0 || r.Height <= 0)
            return new BgraImage(0, 0, []);

        using var buffer = bitmap.LockBuffer(BitmapBufferAccessMode.Read);
        var plane = buffer.GetPlaneDescription(0);
        using var reference = buffer.CreateReference();
        reference.As<IMemoryBufferByteAccess>().GetBuffer(out var data, out _);

        var rowBytes = r.Width * 4;
        var pixels = new byte[rowBytes * r.Height];
        fixed (byte* dst = pixels)
        {
            for (var y = 0; y < r.Height; y++)
            {
                var src = data + plane.StartIndex + (long)(r.Top + y) * plane.Stride + r.Left * 4;
                Buffer.MemoryCopy(src, dst + (long)y * rowBytes, rowBytes, rowBytes);
            }
        }
        return new BgraImage(r.Width, r.Height, pixels);
    }

    public SoftwareBitmap ToSoftwareBitmap() =>
        SoftwareBitmap.CreateCopyFromBuffer(Pixels.AsBuffer(), BitmapPixelFormat.Bgra8, Width, Height, BitmapAlphaMode.Ignore);

    public async Task SavePngAsync(string path)
    {
        using var bitmap = ToSoftwareBitmap();
        await using var file = File.Create(path);
        using var stream = file.AsRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
    }

    public BgraImage Crop(ScreenRect rect)
    {
        var r = rect.Intersect(new ScreenRect(0, 0, Width, Height));
        var pixels = new byte[r.Width * r.Height * 4];
        for (var y = 0; y < r.Height; y++)
            Buffer.BlockCopy(Pixels, ((r.Top + y) * Width + r.Left) * 4, pixels, y * r.Width * 4, r.Width * 4);
        return new BgraImage(r.Width, r.Height, pixels);
    }

    public byte[] Luminance(bool parallel = false)
    {
        var lum = new byte[Width * Height];
        var p = Pixels;
        void Rows(int from, int to)
        {
            for (int i = from * Width, j = i * 4, end = to * Width; i < end; i++, j += 4)
                lum[i] = (byte)((p[j] * 29 + p[j + 1] * 150 + p[j + 2] * 77) >> 8);
        }

        if (!parallel)
            Rows(0, Height);
        else
            Parallel.For(0, (Height + RowChunk - 1) / RowChunk, c => Rows(c * RowChunk, Math.Min(Height, (c + 1) * RowChunk)));
        return lum;
    }

    public const int RowChunk = 64;

    // Nearest-neighbour; for debug images only.
    public BgraImage Downscale(int factor)
    {
        var w = Width / factor;
        var h = Height / factor;
        var pixels = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                Buffer.BlockCopy(Pixels, ((y * factor) * Width + x * factor) * 4, pixels, (y * w + x) * 4, 4);
        return new BgraImage(w, h, pixels);
    }

    // Separable: downscaling averages by area (like rendering at a lower resolution), upscaling is bilinear (for OCR of small text).
    public BgraImage Resize(int width, int height)
    {
        if (width == Width && height == Height)
            return Clone();
        var xWeights = Weights(Width, width);
        var yWeights = Weights(Height, height);

        var tmp = new float[Height * width * 4];
        System.Threading.Tasks.Parallel.For(0, Height, y =>
        {
            var src = y * Width * 4;
            var dst = y * width * 4;
            for (var x = 0; x < width; x++)
            {
                float b = 0, g = 0, r = 0;
                foreach (var (i, w) in xWeights[x])
                {
                    var p = src + i * 4;
                    b += Pixels[p] * w;
                    g += Pixels[p + 1] * w;
                    r += Pixels[p + 2] * w;
                }
                var d = dst + x * 4;
                tmp[d] = b;
                tmp[d + 1] = g;
                tmp[d + 2] = r;
            }
        });

        var pixels = new byte[width * height * 4];
        System.Threading.Tasks.Parallel.For(0, height, y =>
        {
            var dst = y * width * 4;
            for (var x = 0; x < width; x++)
            {
                float b = 0, g = 0, r = 0;
                foreach (var (i, w) in yWeights[y])
                {
                    var p = (i * width + x) * 4;
                    b += tmp[p] * w;
                    g += tmp[p + 1] * w;
                    r += tmp[p + 2] * w;
                }
                var d = dst + x * 4;
                pixels[d] = (byte)Math.Clamp(b + 0.5f, 0, 255);
                pixels[d + 1] = (byte)Math.Clamp(g + 0.5f, 0, 255);
                pixels[d + 2] = (byte)Math.Clamp(r + 0.5f, 0, 255);
                pixels[d + 3] = 255;
            }
        });
        return new BgraImage(width, height, pixels);
    }

    private static (int Index, float Weight)[][] Weights(int from, int to)
    {
        var ratio = from / (double)to;
        var result = new (int, float)[to][];
        for (var o = 0; o < to; o++)
        {
            if (ratio >= 1)
            {
                // Source pixels in [o*ratio, (o+1)*ratio), with partial coverage at the edges.
                double start = o * ratio, end = Math.Min(from, (o + 1) * ratio);
                var list = new List<(int, float)>();
                for (var i = (int)start; i < end; i++)
                {
                    var cover = Math.Min(end, i + 1) - Math.Max(start, i);
                    if (cover > 1e-6)
                        list.Add((i, (float)(cover / (end - start))));
                }
                result[o] = list.ToArray();
            }
            else
            {
                var c = Math.Clamp((o + 0.5) * ratio - 0.5, 0, from - 1);
                var i0 = (int)c;
                var i1 = Math.Min(from - 1, i0 + 1);
                var f = (float)(c - i0);
                result[o] = i1 == i0 ? [(i0, 1f)] : [(i0, 1 - f), (i1, f)];
            }
        }
        return result;
    }

    public void DrawRect(ScreenRect rect, byte r, byte g, byte b, int thickness = 3)
    {
        for (var t = 0; t < thickness; t++)
        {
            for (var x = rect.Left; x < rect.Right; x++)
            {
                Set(x, rect.Top + t, r, g, b);
                Set(x, rect.Bottom - 1 - t, r, g, b);
            }
            for (var y = rect.Top; y < rect.Bottom; y++)
            {
                Set(rect.Left + t, y, r, g, b);
                Set(rect.Right - 1 - t, y, r, g, b);
            }
        }
    }

    public BgraImage Clone() => new(Width, Height, (byte[])Pixels.Clone());

    private void Set(int x, int y, byte r, byte g, byte b)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
            return;
        var i = (y * Width + x) * 4;
        Pixels[i] = b;
        Pixels[i + 1] = g;
        Pixels[i + 2] = r;
    }
}

[ComImport, Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal unsafe interface IMemoryBufferByteAccess
{
    void GetBuffer(out byte* buffer, out uint capacity);
}

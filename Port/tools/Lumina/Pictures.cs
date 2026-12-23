using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Lumina;

/// <summary>
/// A picture being made: colour and alpha per pixel as floats, the top row first. Saved as a PNG, which Overbryce 2.4
/// loads at its own resolution with its alpha channel (soft edges, glows, smoke), unlike the 128 x 128 bitmaps.
/// </summary>
internal sealed class Picture
{
    public readonly int W, H;
    public readonly Vector3[] Rgb;
    public readonly float[] A;

    public Picture(int w, int h)
    {
        W = w;
        H = h;
        Rgb = new Vector3[w * h];
        A = new float[w * h];
    }

    public Vector3 this[int x, int y]
    {
        get => Rgb[y * W + x];
        set => Rgb[y * W + x] = value;
    }

    /// <summary>A picture file stretched (smoothly) to <paramref name="w"/> x <paramref name="h"/>, cropped to the square
    /// of side <paramref name="zoom"/> times its smaller side around (<paramref name="cx"/>, <paramref name="cy"/>) when asked.</summary>
    public static Picture Load(string path, int w, int h, float cx = 0.5f, float cy = 0.5f, float zoom = 0)
    {
        using var src = new Bitmap(path);
        var rect = new RectangleF(0, 0, src.Width, src.Height);
        if (zoom > 0)
        {
            float side = zoom * MathF.Min(src.Width, src.Height);
            rect = new RectangleF(cx * src.Width - side / 2, cy * src.Height - side / 2, side, side);
        }
        using var scaled = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using var wrap = new ImageAttributes();
            wrap.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(src, new Rectangle(0, 0, w, h), rect.X, rect.Y, rect.Width, rect.Height, GraphicsUnit.Pixel, wrap);
        }
        var p = new Picture(w, h);
        var data = scaled.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var row = new byte[w * 4];
        for (int y = 0; y < h; y++)
        {
            Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
            for (int x = 0; x < w; x++)
            {
                p.Rgb[y * w + x] = new Vector3(row[x * 4 + 2], row[x * 4 + 1], row[x * 4]) / 255f;
                p.A[y * w + x] = 1;
            }
        }
        scaled.UnlockBits(data);
        return p;
    }

    /// <summary>From a traced picture (32-bit BGRA, the top row first).</summary>
    public static Picture FromBgra(byte[] bgra, int w, int h)
    {
        var p = new Picture(w, h);
        for (int i = 0; i < w * h; i++)
        {
            p.Rgb[i] = new Vector3(bgra[i * 4 + 2], bgra[i * 4 + 1], bgra[i * 4]) / 255f;
            p.A[i] = 1;
        }
        return p;
    }

    public void Save(string path)
    {
        using var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var row = new byte[W * 4];
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                var c = Vector3.Clamp(Rgb[y * W + x], Vector3.Zero, Vector3.One);
                row[x * 4] = (byte)MathF.Round(c.Z * 255);
                row[x * 4 + 1] = (byte)MathF.Round(c.Y * 255);
                row[x * 4 + 2] = (byte)MathF.Round(c.X * 255);
                row[x * 4 + 3] = (byte)MathF.Round(Math.Clamp(A[y * W + x], 0, 1) * 255);
            }
            Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, row.Length);
        }
        bmp.UnlockBits(data);
        bmp.Save(path, ImageFormat.Png);
    }

    /// <summary>Luminance of every pixel.</summary>
    public float[] Luma() => Rgb.Select(c => 0.3f * c.X + 0.55f * c.Y + 0.15f * c.Z).ToArray();

    /// <summary>A separable Gaussian blur of a channel of <paramref name="w"/> x <paramref name="h"/> values (clamped at the borders).</summary>
    public static float[] Blur(float[] src, int w, int h, float sigma)
    {
        var k = Kernel(sigma);
        int r = k.Length / 2;
        var tmp = new float[src.Length];
        var dst = new float[src.Length];
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float s = 0;
                for (int i = -r; i <= r; i++) s += k[i + r] * src[y * w + Math.Clamp(x + i, 0, w - 1)];
                tmp[y * w + x] = s;
            }
        });
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float s = 0;
                for (int i = -r; i <= r; i++) s += k[i + r] * tmp[Math.Clamp(y + i, 0, h - 1) * w + x];
                dst[y * w + x] = s;
            }
        });
        return dst;
    }

    public static Vector3[] Blur(Vector3[] src, int w, int h, float sigma)
    {
        var r = Blur(src.Select(c => c.X).ToArray(), w, h, sigma);
        var g = Blur(src.Select(c => c.Y).ToArray(), w, h, sigma);
        var b = Blur(src.Select(c => c.Z).ToArray(), w, h, sigma);
        return Enumerable.Range(0, src.Length).Select(i => new Vector3(r[i], g[i], b[i])).ToArray();
    }

    private static float[] Kernel(float sigma)
    {
        int r = Math.Max(1, (int)MathF.Ceiling(sigma * 3));
        var k = new float[2 * r + 1];
        float sum = 0;
        for (int i = -r; i <= r; i++) sum += k[i + r] = MathF.Exp(-i * i / (2 * sigma * sigma));
        for (int i = 0; i < k.Length; i++) k[i] /= sum;
        return k;
    }

    /// <summary>The colour at (u, v) in 0..1 (bilinear, clamped).</summary>
    public Vector3 Sample(float u, float v)
    {
        float x = Math.Clamp(u * W - 0.5f, 0, W - 1.001f), y = Math.Clamp(v * H - 0.5f, 0, H - 1.001f);
        int x0 = (int)x, y0 = (int)y;
        float fx = x - x0, fy = y - y0;
        return Vector3.Lerp(Vector3.Lerp(this[x0, y0], this[x0 + 1, y0], fx), Vector3.Lerp(this[x0, y0 + 1], this[x0 + 1, y0 + 1], fx), fy);
    }
}

/// <summary>The 2.4 pictures of the chapters beyond the portal: glows, memories, the figures (see <see cref="Apparitions"/>).</summary>
internal static class Pictures
{
    /// <summary>The pictures added to the sample by hand (next to Lumina.ani): the paintings at a higher resolution and two dreamy glows.</summary>
    public static readonly string[] Given =
    [
        "Paint001.jpg", "Paint002.jpg", "Paint006.jpg", "Paint012.jpg", "Paint016.jpg", "Haluz1.JPG", "Haluz2.JPG",
        // photographs from the mountains, for the memories
        "__FurkotskyStit1.jpg", "__MlynickaDolina1.jpg", "___TemnosmrecinskePlesa.jpg",
        // and a swim in a pond
        "20181014_132401-r.jpg",
    ];

    /// <summary>The memories, as the pictures that flow through each of the three flashes: the mountains, friends, the sun.</summary>
    public static readonly string[][] Memories =
    [
        ["SnMFK0.png", "SnFurkot.png", "SnMFK1.png", "SnMlynicka.png"],
        ["SnOli0.png", "SnKupanie.png", "SnOli1.png", "SnTemno.png"],
        ["SnSlnko0.png", "SnSlnko1.png"],
    ];

    public static void Generate(string dir, string given, string originals)
    {
        // (the given pictures are only sources: the scene uses what is made of them here)
        foreach (var name in Given)
            if (!File.Exists(Path.Combine(given, name))) throw new FileNotFoundException("A picture of the sample is missing.", Path.Combine(given, name));

        // the warp tunnel's walls: the paintings, their borders feathered into the lining behind them, and the two
        // swirls of light whole. As PNGs with an alpha channel, so that no white of theirs turns see-through.
        Atlas(Paintings.Select(n => Path.Combine(given, $"Paint{n}.jpg")).ToArray(), Path.Combine(dir, PaintingAtlas), AtlasGrid, 0.2f);
        Wall(Path.Combine(given, "Haluz1.JPG"), Path.Combine(dir, "TunelSen.png"), 0);
        Wall(Path.Combine(given, "Haluz2.JPG"), Path.Combine(dir, "TunelVir.png"), 0);
        // the two glows of the far sky: the swirls of light on black, the black turned see-through
        Glow(Path.Combine(given, "Haluz1.JPG"), Path.Combine(dir, "Ziara1.png"), 0.5f, 0.5f, 0.98f);
        Glow(Path.Combine(given, "Haluz2.JPG"), Path.Combine(dir, "Ziara2.png"), 0.56f, 0.52f, 0.9f);
        Soft(Path.Combine(dir, "Svit.png"));
        // the far nebulae behind the figures: the same swirls blurred into soft clouds
        Glow(Path.Combine(given, "Haluz1.JPG"), Path.Combine(dir, "Hmla1.png"), 0.5f, 0.5f, 0.98f, blur: 16);
        Glow(Path.Combine(given, "Haluz2.JPG"), Path.Combine(dir, "Hmla2.png"), 0.56f, 0.52f, 0.9f, blur: 16);
        // milky galaxies far away, and the quasar's disk; a soft ray of light
        Galaxy(Path.Combine(dir, "Galaxia1.png"), 1601, 2, 5f, new Vector3(0.78f, 0.84f, 1f), new Vector3(1f, 0.93f, 0.82f), 7);
        Galaxy(Path.Combine(dir, "Galaxia2.png"), 1611, 3, 3.5f, new Vector3(0.95f, 0.8f, 1f), new Vector3(1f, 0.9f, 0.85f), 8);
        Galaxy(Path.Combine(dir, "Akrecia.png"), 1621, 2, 9f, new Vector3(1f, 0.72f, 0.45f), new Vector3(1f, 0.95f, 0.85f), 5);
        Ray(Path.Combine(dir, "Luc.png"));
        // the dancer's ring of fire, for his apparition: tongues of flame
        FlameRing(Path.Combine(dir, FlameRingPicture));
        // the way on: a dark hole in swirling smoke, in two takes that turn against each other
        Vortex(Path.Combine(dir, "Vir1.png"), 1901, 3, 6f);
        Vortex(Path.Combine(dir, "Vir2.png"), 1911, 2, -4.5f);
        // the memories: each in two dreamy takes, which flow into each other
        Memory(Path.Combine(originals, "MFK.bmp"), Path.Combine(dir, "SnMFK0.png"), 701, new Vector3(0.85f, 0.78f, 1f), 0.5f, 0.5f, 1f, 0f);
        Memory(Path.Combine(originals, "MFK.bmp"), Path.Combine(dir, "SnMFK1.png"), 705, new Vector3(0.7f, 0.9f, 1f), 0.42f, 0.45f, 0.72f, 0.7f);
        Memory(Path.Combine(originals, "oli.bmp"), Path.Combine(dir, "SnOli0.png"), 711, new Vector3(1f, 0.82f, 0.92f), 0.42f, 0.56f, 0.88f, 0f);
        Memory(Path.Combine(originals, "oli.bmp"), Path.Combine(dir, "SnOli1.png"), 715, new Vector3(0.95f, 0.9f, 0.75f), 0.45f, 0.62f, 0.62f, -0.6f);
        Memory(Path.Combine(originals, "Slnko.BMP"), Path.Combine(dir, "SnSlnko0.png"), 721, new Vector3(1f, 0.78f, 0.58f), 0.5f, 0.5f, 1f, 0f);
        Memory(Path.Combine(originals, "Slnko.BMP"), Path.Combine(dir, "SnSlnko1.png"), 725, new Vector3(1f, 0.65f, 0.75f), 0.5f, 0.42f, 0.7f, 0.8f);
        Memory(Path.Combine(given, "__FurkotskyStit1.jpg"), Path.Combine(dir, "SnFurkot.png"), 731, new Vector3(0.8f, 0.85f, 1f), 0.47f, 0.5f, 0.95f, 0.3f);
        Memory(Path.Combine(given, "__MlynickaDolina1.jpg"), Path.Combine(dir, "SnMlynicka.png"), 741, new Vector3(1f, 0.85f, 0.8f), 0.5f, 0.52f, 0.95f, -0.3f);
        Memory(Path.Combine(given, "20181014_132401-r.jpg"), Path.Combine(dir, "SnKupanie.png"), 751, new Vector3(0.75f, 0.95f, 1f), 0.46f, 0.62f, 0.85f, 0.25f);
        Memory(Path.Combine(given, "___TemnosmrecinskePlesa.jpg"), Path.Combine(dir, "SnTemno.png"), 761, new Vector3(0.9f, 1f, 0.85f), 0.5f, 0.55f, 0.95f, -0.25f);
        // the inner tunnel's walls: the three 1998 photographs flowing into each other
        Collage(new[] { "MFK.bmp", "oli.bmp", "Slnko.BMP" }.Select(n => Path.Combine(originals, n)).ToArray(), Path.Combine(dir, MemoryWall));
        // the end of the inner tunnel, a birth canal: pink mucosa
        Mucosa(Path.Combine(dir, MucosaWall));
    }

    /// <summary>The birth canal's walls: mucosa, repeating seamlessly both ways.</summary>
    public const string MucosaWall = "Sliznica.png";

    /// <summary>
    /// Pink mucosa, soft as if seen through tears: folds across it (they run round the tunnel), a mottled red, and
    /// branching veins, all blurred. Its noise repeats, so the picture runs on seamlessly round the tunnel and along it.
    /// </summary>
    private static void Mucosa(string target)
    {
        const int Cell = 512;
        var wall = new Picture(Cell, Cell);
        {
            const int seed = 1701;
            var c = new Vector3[Cell * Cell];
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                float u = (x + 0.5f) / Cell, v = (y + 0.5f) / Cell;
                // folds: ridges across, wavering; light on their crests, dark red in the grooves
                float fold = 0.5f + 0.5f * MathF.Sin(2 * MathF.PI * (4 * v + 0.35f * Fbm(u, v, 3, 3, seed)));
                fold = MathF.Pow(fold, 1.6f);
                float mottle = Fbm(u, v, 6, 4, seed + 1);
                // veins: the thin lines where a warped noise crosses its middle, two sizes
                float w1 = MathF.Abs(Fbm(u + 0.15f * Fbm(u, v, 4, 2, seed + 2), v, 3, 4, seed + 3) - 0.5f);
                float w2 = MathF.Abs(Fbm(u, v + 0.1f * Fbm(u, v, 5, 2, seed + 4), 7, 3, seed + 5) - 0.5f);
                float vein = MathF.Max(1 - Kit.Smooth(0, 0.018f, w1), 0.6f * (1 - Kit.Smooth(0, 0.01f, w2)));
                var flesh = Vector3.Lerp(new Vector3(0.55f, 0.1f, 0.16f), new Vector3(1f, 0.6f, 0.64f), 0.2f + 0.65f * fold);
                flesh *= 0.85f + 0.3f * mottle;
                c[y * Cell + x] = Vector3.Lerp(flesh, new Vector3(0.45f, 0.05f, 0.18f), 0.75f * vein);
            }
            var soft = Picture.Blur(c, Cell, Cell, 2.5f);
            for (int i = 0; i < Cell * Cell; i++)
            {
                wall.Rgb[i] = soft[i];
                wall.A[i] = 1;
            }
        }
        wall.Save(target);
    }

    /// <summary>The inner tunnel's walls: the memories flowing into each other (see <see cref="Collage"/>).</summary>
    public const string MemoryWall = "SnSplyv.png";

    /// <summary>
    /// Pictures flowing into each other in one: each fills the square, and soft clouds of noise choose which shows
    /// where, cross-fading wide, a little blurred, like a dream. Mirrored from patch to patch round the tunnel and along
    /// it, it runs on without a seam.
    /// </summary>
    private static void Collage(string[] sources, string target)
    {
        const int S = 512;
        var pictures = sources.Select(p => Blurred(Picture.Load(p, S, S), 1.5f)).ToArray();
        var wall = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
            var sum = Vector3.Zero;
            float total = 0;
            for (int k = 0; k < pictures.Length; k++)
            {
                float w = MathF.Exp(9 * Fbm(u, v, 2, 3, 1801 + 13 * k));
                sum += pictures[k].Rgb[y * S + x] * w;
                total += w;
            }
            wall.Rgb[y * S + x] = sum / total;
            wall.A[y * S + x] = 1;
        }
        wall.Save(target);
    }

    /// <summary>The paintings (PaintNNN.jpg) on the tunnel's walls.</summary>
    public static readonly string[] Paintings = ["001", "002", "006", "012", "016"];

    /// <summary>The paintings side by side in one picture, <see cref="AtlasGrid"/> × <see cref="AtlasGrid"/> cells from the top left.</summary>
    public const string PaintingAtlas = "TunelMalby.png";

    public const int AtlasGrid = 3;

    /// <summary>An atlas: each picture squared into its cell (left to right, then down), its borders feathered.</summary>
    private static void Atlas(string[] sources, string target, int grid, float feather)
    {
        const int Cell = 512;
        int S = Cell * grid;
        var atlas = new Picture(S, S);
        for (int k = 0; k < sources.Length; k++)
        {
            var p = Picture.Load(sources[k], Cell, Cell);
            int ox = k % grid * Cell, oy = k / grid * Cell;
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                float u = (x + 0.5f) / Cell, v = (y + 0.5f) / Cell, d = MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v));
                int i = (oy + y) * S + ox + x;
                atlas.Rgb[i] = p.Rgb[y * Cell + x];
                atlas.A[i] = Kit.Smooth(0, feather, d);
            }
        }
        atlas.Save(target);
    }

    /// <summary>A picture made square, opaque, its borders fading out over <paramref name="feather"/> of its side.</summary>
    private static void Wall(string source, string target, float feather)
    {
        const int S = 512;
        var p = Picture.Load(source, S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S, d = MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v));
            p.A[y * S + x] = feather > 0 ? Kit.Smooth(0, feather, d) : 1;
        }
        p.Save(target);
    }

    /// <summary>
    /// A glow from a picture of light on black: its brightness becomes the alpha (the black see-through), the colour
    /// is kept at full strength, and a soft ragged round edge fades it out, so the square never shows.
    /// </summary>
    private static void Glow(string source, string target, float cx, float cy, float zoom, float blur = 1.2f)
    {
        const int S = 512;
        var p = Picture.Load(source, S, S, cx, cy, zoom);
        var soft = new Picture(S, S);
        var blurred = Picture.Blur(p.Rgb, S, S, blur);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S, dx = (u - 0.5f) * 2, dy = (v - 0.5f) * 2, r = MathF.Sqrt(dx * dx + dy * dy);
            float edge = 0.78f + 0.18f * Fbm(u, v, 5, 4, 1501);
            var c = blurred[y * S + x];
            float m = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
            float a = Kit.Smooth(0.03f, 0.75f, m) * (1 - Kit.Smooth(edge * 0.55f, edge, r));
            soft[x, y] = m > 1e-3f ? c / MathF.Max(m, 0.35f) : Vector3.Zero;
            soft.A[y * S + x] = a;
        }
        soft.Save(target);
    }

    /// <summary>
    /// A spiral galaxy seen face on, milky and blurred: <paramref name="arms"/> arms winding <paramref name="wind"/> times
    /// as tight towards the middle, a warm core, all of it a haze. Light on black, the black see-through.
    /// </summary>
    private static void Galaxy(string target, int seed, int arms, float wind, Vector3 armColour, Vector3 coreColour, float blur)
    {
        const int S = 512;
        var light = new Vector3[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S, dx = (u - 0.5f) * 2, dy = (v - 0.5f) * 2;
            float r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
            float spiral = MathF.Pow(0.5f + 0.5f * MathF.Cos(arms * a - wind * MathF.Log(r + 0.04f)), 2.5f);
            float dust = 0.5f + 0.5f * Fbm(u, v, 6, 4, seed);
            float disk = MathF.Exp(-3.4f * r) * (1 - Kit.Smooth(0.6f, 0.95f, r));
            float core = MathF.Exp(-r * r * 45);
            light[y * S + x] = armColour * (disk * (0.25f + 1.1f * spiral * dust)) + coreColour * (1.3f * core);
        }
        var blurred = Picture.Blur(light, S, S, blur);
        var p = new Picture(S, S);
        for (int i = 0; i < S * S; i++)
        {
            var c = blurred[i];
            float m = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
            p[i % S, i / S] = m > 1e-3f ? c / MathF.Max(m, 0.3f) : Vector3.Zero;
            p.A[i] = Kit.Smooth(0.01f, 0.7f, m);
        }
        p.Save(target);
    }

    /// <summary>The ring of fire on the dancer's apparition (see <see cref="FlameRing"/>).</summary>
    public const string FlameRingPicture = "SivaPlamene.png";

    /// <summary>
    /// A ring of fire for the ray tracer, the 1998 way (pure white is see-through): uneven tongues of flame licking
    /// outwards, yellow at the ring, orange, then blue at their tips.
    /// </summary>
    private static void FlameRing(string target)
    {
        const int S = 256;
        var p = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f) / S * 2 - 1, dy = (y + 0.5f) / S * 2 - 1;
            float r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
            // the tongues lean as they rise, and lick out unevenly: a few long, many short
            float b = a + 0.9f * MathF.Max(r - 0.7f, 0);
            float tongues = 0.45f + 0.3f * MathF.Sin(11 * b + 1.3f + 1.5f * MathF.Sin(3 * b)) + 0.2f * MathF.Sin(23 * b + 2.1f) + 0.12f * MathF.Sin(41 * b + 0.4f);
            float length = 0.03f + 0.32f * MathF.Pow(Math.Clamp(tongues, 0, 1), 3), q = (r - 0.7f) / length;
            int i = y * S + x;
            p.A[i] = 1;
            p.Rgb[i] = q is < 0 or > 1 || r < 0.66f ? Vector3.One
                : q < 0.45f ? Vector3.Lerp(new Vector3(1f, 0.88f, 0.5f), new Vector3(1f, 0.48f, 0.1f), q / 0.45f)
                : Vector3.Lerp(new Vector3(1f, 0.48f, 0.1f), new Vector3(0.3f, 0.5f, 1f), (q - 0.45f) / 0.55f);
        }
        p.Save(target);
    }

    /// <summary>
    /// Smoke swirling round a dark hole: a soft dark middle, see-through at its edge, ringed by wisps of violet and
    /// blue light that wind in <paramref name="arms"/> arms, broken up by noise and blurred; all of it fades out
    /// raggedly before the picture's edge.
    /// </summary>
    private static void Vortex(string target, int seed, int arms, float wind)
    {
        const int S = 512;
        var light = new Vector3[S * S];
        var dark = new float[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S, dx = (u - 0.5f) * 2, dy = (v - 0.5f) * 2;
            float r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx);
            float smoke = 0.35f + 0.65f * Fbm(u + 0.08f * MathF.Cos(a * 3), v + 0.08f * MathF.Sin(a * 2), 6, 5, seed);
            float spiral = MathF.Pow(0.5f + 0.5f * MathF.Cos(arms * a - wind * MathF.Log(r + 0.05f) + 3 * smoke), 2f);
            float band = Kit.Smooth(0.12f, 0.35f, r) * (1 - Kit.Smooth(0.55f, 0.95f, r));
            var tint = Vector3.Lerp(new Vector3(0.55f, 0.35f, 1f), new Vector3(0.35f, 0.6f, 1f), Fbm(u, v, 3, 2, seed + 1));
            light[y * S + x] = tint * (band * spiral * smoke * 1.4f);
            dark[y * S + x] = 1 - Kit.Smooth(0.08f, 0.42f, r + 0.12f * (smoke - 0.5f));
        }
        var soft = Picture.Blur(light, S, S, 5);
        var hole = Picture.Blur(dark, S, S, 8);
        var p = new Picture(S, S);
        for (int i = 0; i < S * S; i++)
        {
            var c = soft[i];
            float m = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
            // the light, over the dark: where it is dark, the colour goes to a deep violet black
            p.Rgb[i] = Vector3.Lerp(m > 1e-3f ? c / MathF.Max(m, 0.4f) : Vector3.Zero, new Vector3(0.02f, 0.01f, 0.05f), hole[i] * (1 - Kit.Smooth(0, 0.5f, m)));
            p.A[i] = Math.Clamp(Kit.Smooth(0.02f, 0.6f, m) + 0.95f * hole[i], 0, 1);
        }
        p.Save(target);
    }

    /// <summary>A soft ray of light: white, fading out across it like a blur and at both of its ends.</summary>
    private static void Ray(string target)
    {
        const int S = 256;
        var p = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S - 0.5f, v = (y + 0.5f) / S;
            p[x, y] = Vector3.One;
            p.A[y * S + x] = MathF.Exp(-u * u / (2 * 0.13f * 0.13f)) * Kit.Smooth(0, 0.12f, v) * (1 - Kit.Smooth(0.82f, 1f, v));
        }
        p.Save(target);
    }

    /// <summary>A soft round glow: white in the middle, fading to nothing (a sun's light, a star's glare).</summary>
    private static void Soft(string target)
    {
        const int S = 256;
        var p = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f) / S * 2 - 1, dy = (y + 0.5f) / S * 2 - 1, r = MathF.Sqrt(dx * dx + dy * dy);
            p[x, y] = Vector3.One;
            p.A[y * S + x] = MathF.Pow(MathF.Max(0, 1 - r), 2.2f) * (1 - Kit.Smooth(0.9f, 1f, r));
        }
        p.Save(target);
    }

    /// <summary>
    /// A memory: the old photograph (128 x 128) brought up to 512 smoothly and a little blurred, so it is a haze and not
    /// pixels; more colour, a tint, a bloom of its own light; inside a ragged cloud of an edge that fades to nothing.
    /// <paramref name="swirl"/> turns it round its middle, more towards the rim.
    /// </summary>
    private static void Memory(string source, string target, int seed, Vector3 tint, float cx, float cy, float zoom, float swirl)
    {
        const int S = 512;
        // the middle square of the photograph (the 1998 ones are square already); the larger photographs blurred a
        // little less, the 128 x 128 ones enough not to show their pixels
        var src = Picture.Load(source, S, S, 0.5f, 0.5f, 1f);
        using (var size = Image.FromFile(source))
            src = Blurred(src, Math.Min(size.Width, size.Height) > 200 ? 1.1f : 1.6f);
        var bloom = Picture.Blur(src.Rgb.Select(c => Vector3.Max(Vector3.Zero, c - new Vector3(0.55f)) * 2.2f).ToArray(), S, S, 14);
        var dst = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S, dx = (u - 0.5f) * 2, dy = (v - 0.5f) * 2, r = MathF.Sqrt(dx * dx + dy * dy);
            float edge = 0.72f + 0.24f * Fbm(u, v, 4, 5, seed);
            float a = (swirl + 0.5f * Sq(r) * (Fbm(u, v, 3, 3, seed + 3) - 0.5f) * 2) * Sq(Math.Min(r, 1));
            float su = cx + zoom * (dx * MathF.Cos(a) - dy * MathF.Sin(a)) / 2, sv = cy + zoom * (dx * MathF.Sin(a) + dy * MathF.Cos(a)) / 2;
            var c = src.Sample(su, sv);
            int bi = Math.Clamp((int)(sv * S), 0, S - 1) * S + Math.Clamp((int)(su * S), 0, S - 1);
            // colour and contrast (the old photographs are hazy), lifted shadows, the tint, its own glow
            float grey = (c.X + c.Y + c.Z) / 3;
            c = Vector3.Clamp(new Vector3(0.5f) + (Vector3.Lerp(new Vector3(grey), c, 1.4f) - new Vector3(0.5f)) * 1.15f, Vector3.Zero, Vector3.One);
            c = Vector3.Lerp(c, Vector3.One, 0.07f) * Vector3.Lerp(Vector3.One, tint, 0.55f) + bloom[bi] * 0.6f;
            float rim = Kit.Smooth(edge * 0.45f, edge, r);
            c = Vector3.Lerp(c, tint, rim * 0.6f);
            dst[x, y] = Vector3.Min(c, new Vector3(1f));
            // a long soft fall-off, thinned by wisps, so that the picture melts into the sky with no rim
            float fade = 1 - Kit.Smooth(edge * 0.2f, edge, r);
            dst.A[y * S + x] = fade * fade * Math.Min(1f, 0.6f + 0.6f * Fbm(u, v, 6, 4, seed + 7));
        }
        dst.Save(target);
    }

    private static Picture Blurred(Picture p, float sigma)
    {
        var q = new Picture(p.W, p.H);
        Picture.Blur(p.Rgb, p.W, p.H, sigma).CopyTo(q.Rgb, 0);
        Array.Fill(q.A, 1f);
        return q;
    }

    private static float Sq(float x) => x * x;

    // tileable value noise, like the painters'
    private static float Hash(int x, int y, int seed) => Kit.Rnd(x * 7919 + y, seed);

    private static float Noise(float x, float y, int p, int seed)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        int Mod(int a) => ((a % p) + p) % p;
        return Kit.Lerp(Kit.Lerp(Hash(Mod(x0), Mod(y0), seed), Hash(Mod(x0 + 1), Mod(y0), seed), fx),
            Kit.Lerp(Hash(Mod(x0), Mod(y0 + 1), seed), Hash(Mod(x0 + 1), Mod(y0 + 1), seed), fx), fy);
    }

    public static float Fbm(float u, float v, int baseFreq, int octaves, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        int f = baseFreq;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * Noise(u * f, v * f, f, seed + o * 17);
            norm += amp;
            amp *= 0.5f;
            f *= 2;
        }
        return sum / norm;
    }
}

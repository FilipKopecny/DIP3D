using System.Drawing;
using System.Drawing.Imaging;
using System.Numerics;
using System.Runtime.InteropServices;
using Overbryce.Core;
using Overbryce.Core.Model;
using Overbryce.Raytrace;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The two cosmic figures as nebulae: each pose of the 3D figures (<see cref="Figures"/>) is ray-traced where it
/// stands in the sky, from where the astronaut floats, twice: in its colours, and as a white shape on black. The two
/// become a picture of glowing gas in the figure's shape: a soft body of violet shadow that thins out into a glowing
/// rim and a haze, the gold and the fire of the figure shining through as blurred lights, a few stars inside.
/// <para>
/// In the film each figure is a picture facing the astronaut, the size of the figure as he sees it, and its texture
/// changes from key state to key state with "texture morph" on: the poses flow into each other.
/// </para>
/// </summary>
internal static class Apparitions
{
    private const int S = 256;

    /// <summary>The dancer's poses, <see cref="DanceStep"/> seconds of the dance apart, round the whole dance.</summary>
    public const int DancerPoses = 16;
    public const float DanceStep = 0.4f;

    public static string DancerTexture(int k) => $"SivaHmla{((k % DancerPoses) + DancerPoses) % DancerPoses:00}.png";

    /// <summary>The creator: resting, pointing at the astronaut, pointing at the way on; each in two breaths of the cosmic wind.</summary>
    public static string CreatorTexture(int state, int wind) => $"StvHmla{state}{wind & 1}.png";

    /// <summary>Where they are seen from: the astronaut's head when he is at rest.</summary>
    public static readonly Vector3 Eye = Cosmos.Rest + new Vector3(0, 0.8f, 0);

    // ------------------------------------------------------------------ the figures where they stand

    public static GroupElement Dancer(float danceTime)
    {
        var root = new GroupElement("Siva");
        Place(root, Cosmos.DancerAt);
        // as gas the figure dances bigger than in flesh: it turns and sways, round the whole dance
        float phase = danceTime / (DancerPoses * DanceStep);
        var turn = new GroupElement("SivaSmer")
        {
            Beta = MathF.Atan2(Cosmos.Rest.X - Cosmos.DancerAt.X, Cosmos.Rest.Z - Cosmos.DancerAt.Z) / Deg + 28 * MathF.Sin(2 * MathF.PI * phase),
        };
        var sway = new GroupElement("SivaKyv") { Gamma = 13 * MathF.Sin(4 * MathF.PI * phase + 0.6f), Alpha = 6 * MathF.Cos(2 * MathF.PI * phase) };
        var body = new GroupElement("SivaTelo");
        Figures.Dancer(body, danceTime, 0);
        Kit.Scale(body, Cosmos.DancerScale);
        sway.Add(body);
        turn.Add(sway);
        root.Add(turn);
        return root;
    }

    /// <summary>The creator in a state (0 resting, 1 pointing at the astronaut, 2 at the way on); also where his fingertip is.</summary>
    public static GroupElement Creator(int state, int wind, out Vector3 fingertip)
    {
        var root = new GroupElement("Stvoritel");
        Place(root, Cosmos.CreatorAt);
        var turn = new GroupElement("StvoritelSmer") { Beta = MathF.Atan2(Cosmos.Rest.X - Cosmos.CreatorAt.X, Cosmos.Rest.Z - Cosmos.CreatorAt.Z) / Deg };
        var lean = new GroupElement("StvoritelSklon") { Alpha = 14 };
        var body = new GroupElement("StvoritelTelo");
        lean.Add(body);
        turn.Add(lean);
        root.Add(turn);
        var target = state == 2 ? Cosmos.Way : Cosmos.HeroAt(12);
        var local = ToLocal(body, target) / Cosmos.CreatorScale;
        var tip = Figures.Creator(body, 2f * wind, local, state == 0 ? 0 : 1, state == 0 ? 0.15f : 1);
        Kit.Scale(body, Cosmos.CreatorScale);
        fingertip = World(body, tip * Cosmos.CreatorScale);
        return root;
    }

    /// <summary>The creator's fingertip in each state (where the rays of light start).</summary>
    public static readonly Vector3[] CreatorTip = [Tip(0), Tip(1), Tip(2)];

    private static Vector3 Tip(int state)
    {
        Creator(state, 0, out var tip);
        return tip;
    }

    // ------------------------------------------------------------------ how they are framed

    /// <summary>The middle of a figure's picture and half its side, at the figure's distance (the same for all its poses).</summary>
    public static readonly (Vector3 Center, float Half) DancerFrame = Frame(Enumerable.Range(0, DancerPoses).Select(k => Dancer(k * DanceStep)), 1.32f);

    public static readonly (Vector3 Center, float Half) CreatorFrame = Frame(Enumerable.Range(0, 6).Select(i => Creator(i / 2, i % 2, out _)), 1.5f);

    private static (Vector3, float) Frame(IEnumerable<GroupElement> poses, float margin)
    {
        // the bounding box of every part's middle, seen from the eye; then a margin for the size of the parts and the haze
        var points = poses.SelectMany(p => Leaves(p).Select(e => Transforms.World(e).Translation)).ToList();
        var center = points.Aggregate(Vector3.Zero, (a, b) => a + b) / points.Count;
        var (x, y, z) = Kit.Frame(Vector3.Normalize(center - Eye), Vector3.UnitY);
        float d = Vector3.Distance(center, Eye);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (var p in points)
        {
            var v = p - Eye;
            float depth = Vector3.Dot(v, z);
            float px = Vector3.Dot(v, x) / depth * d, py = Vector3.Dot(v, y) / depth * d;
            minX = MathF.Min(minX, px); maxX = MathF.Max(maxX, px); minY = MathF.Min(minY, py); maxY = MathF.Max(maxY, py);
        }
        var mid = center + x * (minX + maxX) / 2 + y * (minY + maxY) / 2;
        float half = MathF.Max(maxX - minX, maxY - minY) / 2 * margin;
        return (mid, half);
    }

    private static IEnumerable<Element> Leaves(Element e) => e is GroupElement g ? g.Children.SelectMany(Leaves) : [e];

    /// <summary>The picture's own axes: right, up and towards the eye.</summary>
    public static (Vector3 X, Vector3 Y, Vector3 Z) Axes(Vector3 center)
    {
        var cam = Camera(center, 1);
        var w = Transforms.World(cam);
        return (Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, w)), Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, w)),
            Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, w)));
    }

    private static CameraElement Camera(Vector3 center, float half)
    {
        float d = Vector3.Distance(center, Eye);
        var cam = new CameraElement("KamHmla") { FieldOfView = 2 * MathF.Atan(half / d) / Deg, Far = 1000 };
        Place(cam, Eye);
        Aim(cam, center);
        return cam;
    }

    // ------------------------------------------------------------------ the pictures

    public static void Generate(string dir)
    {
        var textures = new Dictionary<string, TextureImage?>(StringComparer.OrdinalIgnoreCase);
        TextureImage? Load(string name)
        {
            if (!textures.TryGetValue(name, out var image))
                textures[name] = image = LoadBitmap(Path.Combine(dir, name));
            return image;
        }

        for (int k = 0; k < DancerPoses; k++)
        {
            // the dancer: a dark shadow with a glowing outline, in his glowing ring of fire, the flame in his hand
            var (center, half) = DancerFrame;
            var colour = Trace(Dancer(k * DanceStep), center, half, Pass.Colour, Load);
            var mask = Trace(Dancer(k * DanceStep), center, half, Pass.Mask, Load);
            var fire = Trace(Dancer(k * DanceStep), center, half, Pass.Fire, Load);
            Shadow(colour, mask, fire, 1601).Save(Path.Combine(dir, DancerTexture(k)));
        }
        for (int i = 0; i < 6; i++)
        {
            // the creator: glowing gas; his face, beard and hands show more of their own (pale) colours, so that he is known
            var (center, half) = CreatorFrame;
            var colour = Trace(Creator(i / 2, i % 2, out _), center, half, Pass.Colour, Load);
            var mask = Trace(Creator(i / 2, i % 2, out _), center, half, Pass.Mask, Load);
            Nebula(colour, mask, 1701, 0.8f).Save(Path.Combine(dir, CreatorTexture(i / 2, i % 2)));
        }
    }

    private enum Pass { Colour, Mask, Fire }

    /// <summary>The fire of the dancer: his ring and the flame in his hand.</summary>
    private static bool IsFire(Element e) => e.Name is "SivaKruh" or "SivaOhen";

    /// <summary>
    /// The figure ray-traced from the eye, square, the 1998 way (no glow): in its colours; or as its shape, white on
    /// black; or only its fire, the body black in front of it.
    /// </summary>
    private static Picture Trace(GroupElement figure, Vector3 center, float half, Pass pass, Func<string, TextureImage?> textures)
    {
        if (pass == Pass.Mask)
            foreach (var e in Leaves(figure))
            {
                // the shape alone: the ring of fire and the halo are light, not body
                if (e.Name is "SivaKruh" or "StvSvatoziara") e.Diffuse = new Rgba(0, 0, 0, 0);
                // the clouds he sits on are thin gas, not body
                else if (e.Name.StartsWith("StvOblak", StringComparison.Ordinal)) Kit.Glow(e, C(0.3f, 0.3f, 0.3f));
                else Kit.Glow(e, C(1f, 1f, 1f));
            }
        else if (pass == Pass.Fire)
            foreach (var e in Leaves(figure))
            {
                if (!IsFire(e)) Kit.Glow(e, C(0f, 0f, 0f));
                // the ring as tongues of flame (the 1998 ring's regular teeth would look like a gear wheel)
                else if (e.Name == "SivaKruh") Kit.Glow(e, C(1f, 1f, 1f), 1f, Pictures.FlameRingPicture);
            }
        var scene = new Scene("Hmla");
        scene.Add(figure);
        var cam = Camera(center, half);
        scene.Add(cam);
        scene.SetActiveCamera(cam);
        var setup = new CameraSetup(Transforms.CameraView(cam), cam.FieldOfView, 1f, 1000f);
        var options = new RaytraceOptions
        {
            Settings = new RaytraceSettings { Samples = 25, Shadows = false },
            Classic = true,
            AlphaBlend = true,
            Textures = textures,
            Seed = 7,
        };
        var image = new Raytracer().Render([new FrameStep(scene, setup)], S, S, options);
        return Picture.FromBgra(image.Bgra, S, S);
    }

    /// <summary>
    /// Glowing gas in the figure's shape: the shape (from the mask) blurred into a soft body and a wide haze, thinned
    /// by clouds; violet shadow inside, a glowing rim, the figure's own lights blurred, a few stars. The clouds are the
    /// same in every pose (the same seed), so that the figure moves through them as the poses flow.
    /// </summary>
    private static Picture Nebula(Picture colour, Picture mask, int seed, float own)
    {
        var m = mask.Luma();
        var body = Picture.Blur(m, S, S, 2.6f);
        var haze = Picture.Blur(m, S, S, 9f);
        var lights = Picture.Blur(colour.Rgb, S, S, 1.8f);
        var glare = Picture.Blur(colour.Rgb, S, S, 8f);
        var p = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int i = y * S + x;
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
            float cloud = 0.5f + 0.5f * Pictures.Fbm(u, v, 4, 5, seed), wisp = Pictures.Fbm(u, v, 9, 4, seed + 5);
            float b = body[i], h = haze[i];
            float rim = Math.Clamp(h * 1.6f - b, 0, 1);
            var glow = glare[i];
            float glowL = MathF.Max(glow.X, MathF.Max(glow.Y, glow.Z));
            // the figure's own colours only shine through dimly: the gas stays a shadow, its fire and gold soft lights
            var c = Vector3.Lerp(new Vector3(0.08f, 0.05f, 0.2f), new Vector3(0.3f, 0.2f, 0.52f), cloud * (0.6f + 0.4f * wisp)) * (0.6f + 0.4f * b)
                    + new Vector3(0.6f, 0.4f, 0.9f) * rim * (0.5f + 0.5f * cloud)
                    + lights[i] * own * b + glow * 0.55f;
            if (Kit.Rnd(x * 7919 + y, seed + 9) > 0.993f && b > 0.4f) c += new Vector3(0.6f, 0.55f, 0.7f);
            // a soft shoulder instead of clipping: bright parts stay coloured, never flat white
            p.Rgb[i] = Vector3.Min(c * 1.5f / (Vector3.One + c), Vector3.One);
            // and it thins out before the picture's edge, so that its square never shows
            float edge = Kit.Smooth(0f, 0.1f, MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v)));
            p.A[i] = Math.Clamp(b * (0.55f + 0.45f * cloud) + 0.4f * h * cloud + 0.55f * glowL, 0, 0.94f) * edge;
        }
        return p;
    }

    /// <summary>
    /// The dancer as a shadow: his shape (from the mask) a deep indigo darker than the sky, a few stars in it, outlined
    /// in glowing violet; his gold faint; his ring of fire and the flame in his hand glowing orange in a blue haze, like
    /// a halo. The same clouds in every pose, so that he moves through them as the poses flow.
    /// </summary>
    private static Picture Shadow(Picture colour, Picture mask, Picture fire, int seed)
    {
        var m = mask.Luma();
        var body = Picture.Blur(m, S, S, 1.6f);
        var haze = Picture.Blur(m, S, S, 3.5f);
        var lights = Picture.Blur(colour.Rgb, S, S, 1.5f);
        var flames = Picture.Blur(fire.Rgb, S, S, 1.3f);
        var fireL = fire.Luma();
        var shape = Picture.Blur(fireL, S, S, 1.3f);
        var halo = Picture.Blur(fireL, S, S, 6f);
        var glow = Picture.Blur(fireL, S, S, 2.5f);
        var p = new Picture(S, S);
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            int i = y * S + x;
            float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
            float cloud = 0.5f + 0.5f * Pictures.Fbm(u, v, 4, 5, seed);
            float b = body[i], h = haze[i];
            // the outline: where the wide haze reaches beyond the body
            float rim = Math.Clamp(h * 1.7f - b * 1.4f, 0, 1);
            float heart = Kit.Smooth(0.04f, 0.35f, shape[i]);
            var c = Vector3.Lerp(new Vector3(0.008f, 0.005f, 0.025f), new Vector3(0.035f, 0.025f, 0.08f), cloud) * b
                    + new Vector3(0.6f, 0.55f, 1f) * rim * 1.2f
                    + lights[i] * 0.08f * b
                    + flames[i] * 0.9f + new Vector3(1f, 0.4f, 0.08f) * glow[i] * 0.35f + new Vector3(0.3f, 0.45f, 1f) * halo[i] * 0.5f;
            if (Kit.Rnd(x * 7919 + y, seed + 9) > 0.994f && b > 0.5f) c += new Vector3(0.5f, 0.45f, 0.65f);
            p.Rgb[i] = Vector3.Min(c * 1.5f / (Vector3.One + c), Vector3.One);
            float edge = Kit.Smooth(0f, 0.1f, MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v)));
            p.A[i] = Math.Clamp(0.96f * b + 0.8f * rim + 1.4f * heart + 0.6f * glow[i] + 0.5f * halo[i], 0, 0.97f) * edge;
        }
        return p;
    }

    /// <summary>A bitmap texture as the renderers load it: 128 x 128, the bottom row first, pure white see-through.</summary>
    private static TextureImage? LoadBitmap(string path)
    {
        if (!File.Exists(path)) return null;
        const int N = 128;
        using var src = new Bitmap(path);
        using var scaled = new Bitmap(N, N, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(scaled))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(src, new Rectangle(0, 0, N, N));
        }
        var data = scaled.LockBits(new Rectangle(0, 0, N, N), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var rgba = new byte[N * N * 4];
        var row = new byte[N * 4];
        for (int y = 0; y < N; y++)
        {
            Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
            int dst = (N - 1 - y) * N * 4;
            for (int x = 0; x < N; x++)
            {
                byte b = row[x * 4], gC = row[x * 4 + 1], r = row[x * 4 + 2];
                rgba[dst + x * 4] = r;
                rgba[dst + x * 4 + 1] = gC;
                rgba[dst + x * 4 + 2] = b;
                rgba[dst + x * 4 + 3] = r == 255 && gC == 255 && b == 255 ? (byte)0 : (byte)255;
            }
        }
        scaled.UnlockBits(data);
        return new TextureImage(rgba, N);
    }
}

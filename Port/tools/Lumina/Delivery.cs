using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using Overbryce.Raytrace;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The pictures of the birth (see <see cref="Birth"/>), seen through the newborn's eyes as they open. The classic and
/// modern renderers have no depth of field, so everything blurred is a picture: the delivery room, the surgeon and the
/// midwife, each in <see cref="Levels"/> takes from a soft blur to sharp, which flow into each other ("texture morph")
/// as his sight clears; and the pacifier in the midwife's hand, ray-traced with depth of field at every step of its
/// way to him, so that it sharpens as it comes to where a newborn sees well, and the hand behind it stays soft.
/// <para>
/// Everything here is in metres, seen from his eye at the origin, looking along -Z, up +Y. The film scales it by
/// <see cref="Birth.U"/>.
/// </para>
/// </summary>
internal static class Delivery
{
    /// <summary>How many takes of the room and of the faces, from the most blurred (0) to sharp.</summary>
    public const int Levels = 12;

    /// <summary>How many steps the pacifier takes on its way to him, a picture each.</summary>
    public const int PacifierSteps = 15;

    public static string Room(int level) => $"ZrIzba{level:00}.png";
    public static string Surgeon(int level) => $"ZrChirurg{level:00}.png";
    public static string Midwife(int level) => $"ZrPorodna{level:00}.png";
    public static string Pacifier(int step) => $"ZrCumel{step:00}.png";
    public const string Eyelid = "ZrViecko.png";

    // ------------------------------------------------------------------ where things are

    /// <summary>Where the surgeon's and the midwife's heads come to, leaning in over him, and how they tilt (degrees).</summary>
    public static readonly Vector3 SurgeonAt = new(-0.2f, 0.035f, -0.43f), MidwifeAt = new(0.19f, 0.05f, -0.41f);

    public const float SurgeonTilt = -14, MidwifeTilt = 16;

    /// <summary>Half the side of a face's picture, at the head.</summary>
    public const float FaceHalf = 0.18f;

    /// <summary>The room's picture: a ceiling this far away, a little larger than he sees of it.</summary>
    public const float RoomDistance = 2.2f;

    public const int RoomW = 640, RoomH = 360;

    /// <summary>The operating lamp's middle on the room's picture (0..1, from the top left).</summary>
    public static readonly Vector2 LampOnPicture = new(0.5f, 0.32f);

    /// <summary>Where a newborn sees sharply.</summary>
    public const float Focus = 0.112f;

    /// <summary>The pacifier's way, 0 to 1: from up on the right, where the midwife holds it, to just in front of him.</summary>
    public static Vector3 PacifierAt(float u) =>
        Lerp(new Vector3(0.34f, 0.04f, -0.62f), new Vector3(-0.022f, -0.03f, -0.125f), u) + new Vector3(0, 0.04f * MathF.Sin(MathF.PI * u), 0);

    /// <summary>The pacifier's own axes on its way: turned to the midwife at first, then facing him.</summary>
    public static (Vector3 X, Vector3 Y, Vector3 Z) PacifierAxes(float u)
    {
        var p = PacifierAt(u);
        var toEye = Vector3.Normalize(-p);
        var forward = Vector3.Normalize(toEye + new Vector3(0.55f, 0.15f, 0) * (1 - u) + new Vector3(0.12f, -0.08f, 0));
        // rolled, so that her hand comes from the right and a little below her face, not across it
        var (x, y, z) = Frame(forward, Vector3.UnitY);
        float c = MathF.Cos(-38 * Deg), s = MathF.Sin(-38 * Deg);
        return (x * c + y * s, y * c - x * s, z);
    }

    /// <summary>Step <paramref name="k"/> along the pacifier's way (0 to 1), easing in and out.</summary>
    public static float PacifierStep(int k) => Smooth(0, 1, k / (float)(PacifierSteps - 1));

    /// <summary>The middle of the pacifier's picture (it reaches to the hand) and half its side.</summary>
    public static Vector3 PacifierFrame(float u)
    {
        var (x, y, z) = PacifierAxes(u);
        return PacifierAt(u) + x * 0.035f + y * 0.03f - z * 0.03f;
    }

    public const float PacifierHalf = 0.1f;

    /// <summary>The axes of a picture at <paramref name="center"/>, facing the eye: right, up and towards the eye.</summary>
    public static (Vector3 X, Vector3 Y, Vector3 Z) Axes(Vector3 center)
    {
        var w = Transforms.World(Camera(center, 0.1f));
        return (Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, w)), Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, w)),
            Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, w)));
    }

    private static CameraElement Camera(Vector3 center, float half)
    {
        var cam = new CameraElement("KamOko") { FieldOfView = 2 * MathF.Atan(half / center.Length()) / Deg, Far = 100 };
        Aim(cam, center);
        return cam;
    }

    // ------------------------------------------------------------------ the people and the pacifier

    private static readonly Rgba Skin = C(0.93f, 0.74f, 0.63f), SkinMidwife = C(0.96f, 0.79f, 0.69f);
    private static readonly Rgba Green = C(0.27f, 0.55f, 0.47f), MaskBlue = C(0.62f, 0.8f, 0.84f), Pink = C(0.93f, 0.62f, 0.73f), Blue = C(0.55f, 0.7f, 0.88f);

    private static T Matte<T>(T e, Rgba c, float spec = 0.12f) where T : Element => Mat(e, c, ambient: 0.45f, spec: spec, shine: 0.2f);

    private static SphereElement Ball(GroupElement g, string name, Vector3 p, float r, Rgba c, float spec = 0.12f)
    {
        var s = new SphereElement(name) { Radius = r, QualityX = 24, QualityY = 16 };
        Place(s, p);
        g.Add(Matte(s, c, spec));
        return s;
    }

    private static void Limb(GroupElement g, string name, Vector3 a, Vector3 b, float r0, float r1, Rgba c, bool tip = true)
    {
        Figures.Limb(g, name, a, b, r0, r1, e => Matte(e, c), 16);
        if (tip) Ball(g, name + "K", b, r1, c);
    }

    /// <summary>An eye looking straight ahead, its upper lid a little lowered, the cheek pushed up under it by a smile.</summary>
    private static void Eye(GroupElement g, string name, float side, Rgba iris, Rgba skin)
    {
        float x = side * 0.031f;
        Ball(g, name + "Bielko", new Vector3(x, 0.014f, 0.074f), 0.0125f, C(0.96f, 0.96f, 0.95f), 0.6f);
        Ball(g, name + "Duhovka", new Vector3(x, 0.014f, 0.0815f), 0.0084f, iris, 0.5f);
        Ball(g, name + "Zrenica", new Vector3(x, 0.014f, 0.0878f), 0.0043f, C(0.03f, 0.03f, 0.04f), 0.8f);
        var light = new SphereElement(name + "Odlesk") { Radius = 0.0016f, QualityX = 8, QualityY = 6 };
        Place(light, new Vector3(x + 0.003f, 0.018f, 0.0915f));
        g.Add(Glow(light, C(1f, 1f, 1f)));
        Ball(g, name + "Viecko", new Vector3(x, 0.0235f, 0.0735f), 0.0127f, skin);
        Ball(g, name + "Licko", new Vector3(x, -0.004f, 0.07f), 0.0125f, skin);
    }

    private static void Head(GroupElement g, Rgba skin)
    {
        Ball(g, "Lebka", new Vector3(0, 0.015f, 0), 0.088f, skin);
        Ball(g, "Tvar", new Vector3(0, -0.028f, 0.014f), 0.072f, skin);
        Ball(g, "Brada", new Vector3(0, -0.068f, 0.032f), 0.042f, skin);
        foreach (float side in new[] { -1f, 1f })
            Ball(g, side < 0 ? "UchoP" : "UchoL", new Vector3(side * 0.086f, -0.005f, -0.004f), 0.02f, skin);
        Limb(g, "Krk", new Vector3(0, -0.07f, -0.02f), new Vector3(0, -0.17f, -0.035f), 0.046f, 0.05f, skin, tip: false);
    }

    /// <summary>The surgeon: green cap and gown, a mask, and eyes that smile above it.</summary>
    public static GroupElement SurgeonModel()
    {
        var g = new GroupElement("Chirurg");
        Head(g, Skin);
        foreach (float side in new[] { -1f, 1f })
        {
            Eye(g, side < 0 ? "OkoP" : "OkoL", side, C(0.3f, 0.19f, 0.1f), Skin);
            Limb(g, side < 0 ? "ObociePr" : "ObocieL", new Vector3(side * 0.015f, 0.043f, 0.082f), new Vector3(side * 0.05f, 0.036f, 0.073f), 0.0042f, 0.0032f, C(0.3f, 0.2f, 0.14f));
            Limb(g, side < 0 ? "SnurkaP" : "SnurkaL", new Vector3(side * 0.066f, -0.012f, 0.052f), new Vector3(side * 0.086f, 0.002f, 0.0f), 0.0025f, 0.0025f, C(0.95f, 0.95f, 0.95f));
        }
        Ball(g, "Rusko", new Vector3(0, -0.028f, 0.016f), 0.0765f, MaskBlue);
        Ball(g, "RuskoNos", new Vector3(0, -0.012f, 0.077f), 0.019f, MaskBlue);
        Ball(g, "Ciapka", new Vector3(0, 0.05f, -0.012f), 0.093f, Green);
        Limb(g, "Plast", new Vector3(0, -0.13f, -0.035f), new Vector3(0, -0.26f, -0.06f), 0.07f, 0.17f, Green, tip: false);
        return g;
    }

    /// <summary>The midwife: a pink cap, her hair at the sides, a smile, rosy cheeks.</summary>
    public static GroupElement MidwifeModel()
    {
        var g = new GroupElement("Porodna");
        Head(g, SkinMidwife);
        foreach (float side in new[] { -1f, 1f })
        {
            Eye(g, side < 0 ? "OkoP" : "OkoL", side, C(0.22f, 0.42f, 0.48f), SkinMidwife);
            Limb(g, side < 0 ? "ObocieP" : "ObocieL", new Vector3(side * 0.014f, 0.047f, 0.082f), new Vector3(side * 0.05f, 0.041f, 0.072f), 0.0038f, 0.003f, C(0.4f, 0.27f, 0.18f));
            Ball(g, side < 0 ? "VlasyP" : "VlasyL", new Vector3(side * 0.066f, 0.0f, -0.035f), 0.052f, C(0.38f, 0.23f, 0.14f));
            Ball(g, side < 0 ? "NausnicaP" : "NausnicaL", new Vector3(side * 0.088f, -0.026f, 0.002f), 0.005f, C(1f, 0.8f, 0.35f), 0.8f);
            var cheek = new SphereElement(side < 0 ? "LicoP" : "LicoL") { Radius = 0.019f, QualityX = 16, QualityY = 12 };
            Place(cheek, new Vector3(side * 0.043f, -0.024f, 0.071f));
            g.Add(Mat(cheek, C(1f, 0.5f, 0.55f, 0.35f), ambient: 0.5f, spec: 0));
        }
        Ball(g, "NosKoren", new Vector3(0, 0.002f, 0.082f), 0.0085f, SkinMidwife);
        Ball(g, "Nos", new Vector3(0, -0.012f, 0.086f), 0.0115f, SkinMidwife);
        // the smile: a curve of beads along the face
        for (int i = 0; i < 9; i++)
        {
            float x = -0.025f + 0.05f * i / 8, y = -0.046f + 0.011f * (x / 0.025f) * (x / 0.025f);
            float z = 0.014f + MathF.Sqrt(MathF.Max(0, 0.072f * 0.072f - x * x - (y + 0.028f) * (y + 0.028f))) - 0.0015f;
            Ball(g, $"Usmev{i}", new Vector3(x, y, z), 0.0042f, C(0.78f, 0.36f, 0.42f), 0.4f);
        }
        Ball(g, "Ciapka", new Vector3(0, 0.056f, -0.02f), 0.092f, Pink);
        Limb(g, "Plast", new Vector3(0, -0.13f, -0.035f), new Vector3(0, -0.26f, -0.06f), 0.07f, 0.17f, Blue, tip: false);
        return g;
    }

    /// <summary>The pacifier, its teat towards +Z, held by the ring at its back between the midwife's thumb and finger.</summary>
    public static GroupElement PacifierModel()
    {
        var g = new GroupElement("Cumel");
        var silicone = C(1f, 0.88f, 0.68f, 0.92f);
        Figures.Limb(g, "Bradavka", new Vector3(0, 0, 0.002f), new Vector3(0, 0, 0.018f), 0.0055f, 0.007f, e => Mat(e, silicone, ambient: 0.5f, spec: 0.7f, shine: 0.6f), 20);
        var bulb = new SphereElement("BradavkaHrot") { Radius = 0.0088f, QualityX = 20, QualityY = 14 };
        Place(bulb, new Vector3(0, 0, 0.021f));
        g.Add(Mat(bulb, silicone, ambient: 0.5f, spec: 0.7f, shine: 0.6f));
        foreach (var (name, z, turn) in new[] { ("StitPredok", 0.0015f, 0f), ("StitZadok", -0.0015f, 180f) })
        {
            var shield = new DiskElement(name) { InnerRadius = 0, OuterRadius = 0.025f, SweepAngle = 360, QualityX = 40, QualityY = 2, Beta = turn };
            Place(shield, new Vector3(0, 0, z));
            g.Add(Mat(shield, C(0.55f, 0.8f, 0.96f), ambient: 0.5f, spec: 0.5f, shine: 0.5f));
        }
        var rim = new TorusElement("StitOkraj") { TubeRadius = 0.0017f, RingRadius = 0.025f, QualityX = 10, QualityY = 40 };
        g.Add(Mat(rim, C(0.5f, 0.75f, 0.92f), ambient: 0.5f, spec: 0.5f, shine: 0.5f));
        foreach (float side in new[] { -1f, 1f })
        {
            var hole = new DiskElement(side < 0 ? "DierkaP" : "DierkaL") { InnerRadius = 0, OuterRadius = 0.0042f, SweepAngle = 360, QualityX = 20, QualityY = 1 };
            Place(hole, new Vector3(side * 0.0145f, 0.003f, 0.0017f));
            g.Add(Mat(hole, C(0.35f, 0.55f, 0.72f), ambient: 0.5f, spec: 0.3f));
        }
        Ball(g, "Gombik", new Vector3(0, 0, -0.005f), 0.0085f, C(0.96f, 0.96f, 0.98f), 0.5f);
        var ring = new TorusElement("Kruzok") { TubeRadius = 0.0025f, RingRadius = 0.015f, QualityX = 12, QualityY = 36, Beta = 90 };
        Place(ring, new Vector3(0, 0, -0.019f));
        g.Add(Mat(ring, C(0.98f, 0.78f, 0.84f), ambient: 0.5f, spec: 0.5f, shine: 0.5f));

        // her hand: thumb and forefinger pinch the ring's far end, the other fingers curled, the arm going off up and back
        var skin = SkinMidwife;
        Limb(g, "PalecA", new Vector3(0.035f, -0.02f, -0.085f), new Vector3(0.013f, -0.012f, -0.052f), 0.0105f, 0.009f, skin);
        Limb(g, "PalecB", new Vector3(0.013f, -0.012f, -0.052f), new Vector3(-0.001f, -0.004f, -0.037f), 0.009f, 0.0082f, skin);
        Limb(g, "UkazovakA", new Vector3(0.042f, 0.03f, -0.076f), new Vector3(0.021f, 0.021f, -0.053f), 0.0088f, 0.0078f, skin);
        Limb(g, "UkazovakB", new Vector3(0.021f, 0.021f, -0.053f), new Vector3(0.006f, 0.007f, -0.037f), 0.0078f, 0.007f, skin);
        for (int f = 0; f < 3; f++)
        {
            var knuckle = new Vector3(0.05f + 0.004f * f, 0.016f - 0.016f * f, -0.085f - 0.003f * f);
            var mid = knuckle + new Vector3(-0.022f, -0.004f, 0.012f);
            var tip = mid + new Vector3(0.004f, -0.006f, -0.018f);
            Limb(g, $"Prst{f}A", knuckle, mid, 0.0085f - 0.0008f * f, 0.0078f - 0.0008f * f, skin);
            Limb(g, $"Prst{f}B", mid, tip, 0.0078f - 0.0008f * f, 0.007f - 0.0008f * f, skin);
        }
        Ball(g, "Dlan", new Vector3(0.066f, 0.006f, -0.104f), 0.037f, skin);
        Limb(g, "Zapastie", new Vector3(0.07f, 0.015f, -0.11f), new Vector3(0.1f, 0.05f, -0.165f), 0.034f, 0.029f, skin, tip: false);
        Limb(g, "Predlaktie", new Vector3(0.1f, 0.05f, -0.165f), new Vector3(0.21f, 0.13f, -0.33f), 0.029f, 0.036f, skin, tip: false);
        Limb(g, "Rukav", new Vector3(0.15f, 0.085f, -0.235f), new Vector3(0.27f, 0.17f, -0.42f), 0.047f, 0.058f, Blue, tip: false);
        return g;
    }

    // ------------------------------------------------------------------ the pictures

    public static void Generate(string dir)
    {
        RoomPictures(dir);
        EyelidPicture(Path.Combine(dir, Eyelid));
        FacePictures(SurgeonModel, SurgeonAt, SurgeonTilt, Surgeon, dir);
        FacePictures(MidwifeModel, MidwifeAt, MidwifeTilt, Midwife, dir);
        for (int k = 0; k < PacifierSteps; k++)
        {
            float u = PacifierStep(k);
            var center = PacifierFrame(u);
            GroupElement Build()
            {
                var (x, y, z) = PacifierAxes(u);
                return Placed(PacifierModel(), PacifierAt(u), x, y, z);
            }
            var colour = Trace(Build(), center, PacifierHalf, 768, mask: false, aperture: 0.007f, samples: 48);
            var mask = Trace(Build(), center, PacifierHalf, 768, mask: true, aperture: 0.007f, samples: 48);
            Cut(colour, mask, 0.06f).Save(Path.Combine(dir, Pacifier(k)));
        }
    }

    /// <summary>
    /// A model at <paramref name="at"/>, its axes turned onto x, y and z. A group turns about its parent's origin, not
    /// about its own position, so the turn is in a group inside the one that is placed.
    /// </summary>
    private static GroupElement Placed(GroupElement model, Vector3 at, Vector3 x, Vector3 y, Vector3 z)
    {
        var place = new GroupElement(model.Name + "Miesto");
        Place(place, at);
        Orient(model, x, y, z, model.Name);
        place.Add(model);
        return place;
    }

    /// <summary>How blurred take <paramref name="level"/> is, for a picture <paramref name="size"/> pixels across.</summary>
    private static float Sigma(int level, int size) => 0.075f * size * MathF.Pow(1 - level / (float)(Levels - 1), 1.7f);

    private static void FacePictures(Func<GroupElement> model, Vector3 at, float tilt, Func<int, string> name, string dir)
    {
        const int S = 384;
        GroupElement Build()
        {
            var (x0, y0, z) = Frame(Vector3.Normalize(-at), Vector3.UnitY);
            float c = MathF.Cos(tilt * Deg), s = MathF.Sin(tilt * Deg);
            return Placed(model(), at, x0 * c + y0 * s, y0 * c - x0 * s, z);
        }
        var center = at + new Vector3(0, -0.012f, 0);
        var sharp = Cut(Trace(Build(), center, FaceHalf, S, mask: false), Trace(Build(), center, FaceHalf, S, mask: true), 0.1f);
        for (int k = 0; k < Levels; k++)
            Blurred(sharp, Sigma(k, S)).Save(Path.Combine(dir, name(k)));
    }

    /// <summary>
    /// A model ray-traced from the eye, square, lit by the operating lamp behind it and a soft light from where the
    /// newborn lies; or as its shape, white on black. With an aperture, what is not at <see cref="Focus"/> blurs.
    /// </summary>
    private static Picture Trace(GroupElement model, Vector3 center, float half, int size, bool mask, float aperture = 0, int samples = 25)
    {
        var scene = new Scene("Porod");
        if (mask)
            foreach (var e in Leaves(model)) Glow(e, C(1f, 1f, 1f));
        scene.Add(model);
        scene.Add(Light("SvetloLampa", new Vector3(0, 0.9f, -2.2f), C(1f, 0.97f, 0.92f), ambient: C(0.32f, 0.32f, 0.34f)));
        scene.Add(Light("SvetloOdspodu", new Vector3(0.15f, -0.25f, 0.4f), C(0.75f, 0.68f, 0.62f)));
        var cam = Camera(center, half);
        scene.Add(cam);
        scene.SetActiveCamera(cam);
        var setup = new CameraSetup(Transforms.CameraView(cam), cam.FieldOfView, 0.01f, 100f, aperture, Focus);
        var options = new RaytraceOptions
        {
            Settings = new RaytraceSettings { Samples = samples, Shadows = false, Geometry = RaytraceGeometry.Smooth },
            Modern = new ModernSettings { Bloom = false },
            Classic = false,
            AlphaBlend = true,
            Seed = 11,
        };
        var image = new Raytracer().Render([new FrameStep(scene, setup)], size, size, options);
        return Picture.FromBgra(image.Bgra, size, size);
    }

    private static IEnumerable<Element> Leaves(Element e) => e is GroupElement g ? g.Children.SelectMany(Leaves) : [e];

    /// <summary>
    /// The colour cut out by the mask (both on black, so the colour of a pixel the shape half covers is half dark):
    /// the shape's own colour, its coverage as alpha, faded out towards the picture's edge.
    /// </summary>
    private static Picture Cut(Picture colour, Picture mask, float edge)
    {
        int w = colour.W, h = colour.H;
        var m = mask.Luma();
        float full = m.OrderBy(v => v).ElementAt((int)(m.Length * 0.998f));
        var p = new Picture(w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int i = y * w + x;
            float a = Clamp01(m[i] / MathF.Max(full, 1e-3f));
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            float fade = Smooth(0, edge, MathF.Min(MathF.Min(u, 1 - u), MathF.Min(v, 1 - v)));
            p.Rgb[i] = a > 0.02f ? Vector3.Min(colour.Rgb[i] / a, Vector3.One) : colour.Rgb[i];
            p.A[i] = a * fade;
        }
        return p;
    }

    /// <summary>A picture blurred with its alpha (premultiplied, so that no dark fringe creeps in from the see-through).</summary>
    private static Picture Blurred(Picture p, float sigma)
    {
        if (sigma < 0.4f) return p;
        int n = p.W * p.H;
        var pre = new Vector3[n];
        for (int i = 0; i < n; i++) pre[i] = p.Rgb[i] * p.A[i];
        var rgb = Picture.Blur(pre, p.W, p.H, sigma);
        var a = Picture.Blur(p.A, p.W, p.H, sigma);
        var q = new Picture(p.W, p.H);
        for (int i = 0; i < n; i++)
        {
            q.A[i] = a[i];
            q.Rgb[i] = a[i] > 1e-3f ? Vector3.Min(rgb[i] / a[i], Vector3.One) : Vector3.Zero;
        }
        return q;
    }

    /// <summary>
    /// The delivery room as he sees it, lying on his back: a pale ceiling with faint tiles, the round operating lamp
    /// above him with its ring of bright lenses, a second lamp off to the side. In <see cref="Levels"/> takes.
    /// </summary>
    private static void RoomPictures(string dir)
    {
        const int W = RoomW, H = RoomH;
        var p = new Picture(W, H);
        var lamp = new Vector2(LampOnPicture.X * W, LampOnPicture.Y * H);
        var second = new Vector2(0.88f * W, 0.06f * H);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            var q = new Vector2(x + 0.5f, y + 0.5f);
            float u = q.X / W, v = q.Y / H;
            // the ceiling: warm white in the lamp's light, cooler towards the edges, faint lines of tiles
            float r = Vector2.Distance(q, lamp) / H;
            var c = Vector3.Lerp(new Vector3(0.95f, 0.94f, 0.9f), new Vector3(0.58f, 0.66f, 0.66f), Smooth(0.15f, 1.1f, r));
            float tu = (u * 8.3f + v * 0.6f) % 1, tv = (v * 4.7f - u * 0.3f + 10) % 1;
            if (MathF.Min(MathF.Min(tu, 1 - tu), MathF.Min(tv, 1 - tv)) < 0.012f) c *= 0.9f;
            // the lamp: an arm up to the ceiling, a grey housing, a darker rim, seven bright lenses and the handle
            if (MathF.Abs(q.X - lamp.X - 0.25f * (lamp.Y - q.Y)) < 9 && q.Y < lamp.Y) c = new Vector3(0.62f, 0.64f, 0.66f);
            float d = Vector2.Distance(q, lamp);
            if (d < 0.27f * H) c = d > 0.245f * H ? new Vector3(0.5f, 0.52f, 0.55f) : new Vector3(0.82f, 0.84f, 0.86f);
            for (int k = 0; k < 7; k++)
            {
                var lens = k == 0 ? lamp : lamp + 0.15f * H * new Vector2(MathF.Cos(k * MathF.PI / 3 + 0.3f), MathF.Sin(k * MathF.PI / 3 + 0.3f));
                float dl = Vector2.Distance(q, lens) / (0.055f * H);
                if (dl < 1) c = Vector3.Lerp(new Vector3(1f, 1f, 1f), new Vector3(1f, 0.97f, 0.88f), dl * dl);
            }
            if (d < 0.025f * H) c = new Vector3(0.35f, 0.37f, 0.4f);
            float d2 = Vector2.Distance(q, second);
            if (d2 < 0.16f * H) c = d2 < 0.12f * H ? new Vector3(1f, 0.98f, 0.92f) : new Vector3(0.6f, 0.62f, 0.65f);
            p.Rgb[y * W + x] = c;
            p.A[y * W + x] = 1;
        }
        for (int k = 0; k < Levels; k++)
            Blurred(p, Sigma(k, W) * 0.8f).Save(Path.Combine(dir, Room(k)));
    }

    /// <summary>
    /// An upper eyelid from inside, as light shines through it: warm, opaque, its edge curving up in the middle, soft,
    /// with a darker line of lashes. The lower lid is the same picture turned round.
    /// </summary>
    private static void EyelidPicture(string target)
    {
        const int W = 512, H = 256;
        var p = new Picture(W, H);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
            float edge = 0.85f - 0.25f * (1 - (2 * u - 1) * (2 * u - 1));
            // the light comes through where the lid is thin, near its edge and in the middle; it is darker further up
            float flesh = 0.75f + 0.25f * Pictures.Fbm(u, v, 3, 3, 2101);
            float thin = 0.35f + 0.65f * Smooth(0.05f, edge, v) * (1 - 0.5f * MathF.Abs(2 * u - 1));
            float lashes = 1 - 0.8f * Smooth(edge - 0.09f, edge - 0.01f, v);
            p.Rgb[y * W + x] = Vector3.Lerp(new Vector3(0.55f, 0.1f, 0.08f), new Vector3(1f, 0.55f, 0.3f), thin) * flesh * lashes;
            // see-through below the edge, and along the top rows too: the texture wraps, and an opaque top row
            // would bleed into the bottom edge as a thin line
            p.A[y * W + x] = (1 - Smooth(edge - 0.02f, edge + 0.06f, v)) * Smooth(0.005f, 0.02f, v);
        }
        p.Save(target);
    }
}

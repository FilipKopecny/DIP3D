using System.Globalization;
using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// Outer space beyond the tunnel: dreamy nebulae, galaxies, a quasar. The tunnel spits the two of them out, and two
/// enormous shadowy figures stand in the sky: the cosmic dancer in his ring of fire, and the old bearded creator
/// leaning out of the clouds. The creator points at the astronaut, and three flashes show him his memories, dreamy
/// and surreal (the 1998 photographs <c>MFK</c>, <c>oli</c> and <c>Slnko</c>). Then the dancer's pointing hand and
/// the creator's finger show him the way: a dark opening, which draws him in (the story goes on in <see cref="Inner"/>).
/// </summary>
internal sealed class Cosmos
{
    public const float Duration = 31.5f;

    // the shots (local time)
    private const float CutReveal = 4.5f, CutLook = 9.5f, CutMemory1 = 13f, CutMemory2 = 16.5f, CutMemory3 = 20f, CutWay = 23.5f, CutDrawn = 28.5f;

    /// <summary>The flashes: three memories, and the last one that ends them.</summary>
    private static readonly float[] Flashes = [CutMemory1, CutMemory2, CutMemory3, 23.2f];

    public static IEnumerable<float> KeyTimes()
    {
        var times = new SortedSet<float>();
        for (int i = 0; i <= 63; i++) times.Add(i * 0.5f);
        for (int i = 0; i <= 18; i++) times.Add(i * 0.25f);                   // thrown out, tumbling
        for (int i = 0; i <= 4; i++) times.Add(30.5f + i * 0.25f);            // into the dark
        foreach (float f in Flashes)
            for (int i = -2; i <= 6; i++) times.Add(MathF.Round((f + i * 0.1f) * 100) / 100);
        return times;
    }

    /// <summary>Every camera here sees far: the figures and the sky are hundreds of units away.</summary>
    private const float Far = 460;

    // ------------------------------------------------------------------ the place

    /// <summary>The tunnel's mouth, opening along +X, and where the astronaut comes to rest.</summary>
    private static readonly Vector3 Mouth = Vector3.Zero;
    internal static readonly Vector3 Rest = new(11, 0.5f, 0);

    internal static readonly Vector3 DancerAt = new(68, -34, -46), CreatorAt = new(52, -22, 48);
    internal const float DancerScale = 28, CreatorScale = 30;

    private static readonly Vector3 DancerChest = DancerAt + new Vector3(0, 1.45f * DancerScale, 0);
    private static readonly Vector3 CreatorHead = CreatorAt + new Vector3(0, 1.62f * CreatorScale, 0);

    /// <summary>The way on: the dark opening the dancer and the creator show him.</summary>
    internal static readonly Vector3 Way = Rest + new Vector3(6, -2.5f, -6);

    private static Vector3 Dir(Vector3 from, Vector3 to) => Vector3.Normalize(to - from);

    /// <summary>Where the memories appear: in front of him, between him and the two figures.</summary>
    private static readonly Vector3 MemoryDir = Vector3.Normalize(Dir(Rest, DancerChest) + Dir(Rest, CreatorHead) + new Vector3(0, -0.5f, 0));

    private readonly float t;
    private readonly Scene scene;
    private GroupElement head = null!;
    private Vector3 hero, front, fingertip;

    private Cosmos(float t, float offset)
    {
        this.t = t;
        scene = new Scene("Vesmir" + (t + offset).ToString("0.0#", CultureInfo.InvariantCulture)) { AniTime = t + offset };
    }

    public static Scene Build(float t, float offset)
    {
        var c = new Cosmos(t, offset);
        c.Compose();
        return c.scene;
    }

    private void Compose()
    {
        // opaque first
        Sky();
        Pair();
        Lights();
        // then the far translucent things, the figures, the memories, near things last
        Glows();
        Quasar();
        Tube();
        Dancer();
        Creator();
        Beams();
        Memories();
        Opening();
        Cameras();
        // white flashes of the memories, and the dark at the end
        var cam = scene.ActiveCamera!;
        float white = Flashes.Select(f => Window(t, f - 0.05f, f + 0.06f, f + 0.1f, f + (f == 23.2f ? 0.7f : 0.35f))).Max();
        bool nearFlash = Flashes.Any(f => t > f - 0.25f && t < f + 1.1f);
        if (t < 1.2f) Riders.Veil(scene, cam, 1 - Smooth(0, 0.7f, t), C(1f, 0.98f, 0.96f));
        else if (nearFlash) Riders.Veil(scene, cam, 0.15f * white, C(1f, 0.95f, 0.88f));
        else if (t > 30.2f) Riders.Veil(scene, cam, Smooth(30.6f, 31.45f, t), C(0f, 0f, 0f));
    }

    // ================================================================== the sky

    private void Sky()
    {
        // the night of the opening: the same nebula sky and small twinkling stars, travelling with the camera
        var sky = Glow(new SphereElement("VesmirObloha") { Radius = 380, QualityX = 48, QualityY = 24, Alpha = -90, Beta = 200 }, Gray(1f), tex: "Hmlovina.bmp");
        Place(sky, CameraEye());
        scene.Add(sky);
        var stars = new GroupElement("VesmirHviezdy");
        Place(stars, CameraEye());
        for (int i = 0; i < 70; i++)
        {
            float z = Rnd(i, 1101) * 2 - 1, phi = Rnd(i, 1102) * MathF.PI * 2, rr = MathF.Sqrt(1 - z * z);
            var d = new Vector3(rr * MathF.Cos(phi), z, rr * MathF.Sin(phi));
            // as big as the opening's stars look (there at 90, here at 330)
            float size = (0.16f + 0.3f * MathF.Pow(Rnd(i, 1103), 3)) * 3.7f, twinkle = 0.7f + 0.28f * Wave(t, 1.1f + 2 * Rnd(i, 1104), Rnd(i, 1105));
            var tint = Rnd(i, 1106) switch { < 0.3f => C(0.75f, 0.85f, 1f), < 0.5f => C(1f, 0.88f, 0.7f), _ => C(1f, 1f, 1f) };
            var star = Glow(new SphereElement($"VesmirHviezda{i}") { Radius = size, QualityX = 6, QualityY = 4 }, Mul(tint, twinkle));
            Place(star, d * 330);
            stars.Add(star);
        }
        scene.Add(stars);
    }

    /// <summary>Where the active camera will be (the sky is placed before the cameras are made).</summary>
    private Vector3 CameraEye() => ShotEye(t);

    private void Glows()
    {
        // far nebulae, large and soft (the two Haluz pictures blurred, their black see-through): off to the side of
        // the dancer and of the creator, two more about the sky, turning slowly
        (string Tex, Vector3 Dir, float R, float Spin, float Alpha)[] all =
        [
            ("Hmla1.png", Dir(Rest, DancerChest) + new Vector3(0.9f, 0.55f, -0.5f), 120, 1.2f, 0.32f),
            ("Hmla2.png", Dir(Rest, CreatorHead) + new Vector3(-0.5f, 0.8f, 0.7f), 110, -0.9f, 0.3f),
            ("Hmla2.png", new Vector3(-0.7f, 0.45f, -0.6f), 95, 1.5f, 0.28f),
            ("Hmla1.png", new Vector3(-0.5f, -0.35f, 0.8f), 85, -1.6f, 0.25f),
        ];
        for (int i = 0; i < all.Length; i++)
        {
            var (tex, dir, r, spin, alpha) = all[i];
            var d = Vector3.Normalize(dir);
            var glow = Glow(new DiskElement($"Ziara{i}") { InnerRadius = 0, OuterRadius = r, SweepAngle = 360, QualityX = 40, QualityY = 3 },
                C(0.85f, 0.82f, 0.9f), alpha, tex, glow: 1f);
            Place(glow, Rest + d * 330);
            PointZ(glow, -d);
            glow.Gamma = spin * t + 70 * i;
            scene.Add(glow);
        }

        // milky galaxies far away, seen at a slant, so most are ellipses
        (string Tex, Vector3 Dir, Vector3 Tilt, float R, float Alpha)[] galaxies =
        [
            ("Galaxia1.png", new Vector3(0.6f, 0.25f, 0.75f), new Vector3(0.3f, 1f, 0.1f), 34, 0.55f),
            ("Galaxia2.png", new Vector3(-0.85f, 0.15f, 0.35f), new Vector3(1f, 0.4f, -0.3f), 26, 0.5f),
            ("Galaxia1.png", new Vector3(0.2f, -0.5f, -0.85f), new Vector3(0f, 0.3f, 1f), 22, 0.45f),
            ("Galaxia2.png", new Vector3(0.75f, 0.6f, -0.3f), new Vector3(-0.6f, 1f, 0.4f), 18, 0.45f),
            ("Galaxia1.png", new Vector3(-0.3f, 0.8f, -0.5f), new Vector3(0.8f, 0.2f, 0.6f), 15, 0.4f),
        ];
        for (int i = 0; i < galaxies.Length; i++)
        {
            var (tex, dir, tilt, r, alpha) = galaxies[i];
            var d = Vector3.Normalize(dir);
            var galaxy = Glow(new DiskElement($"Galaxia{i}") { InnerRadius = 0, OuterRadius = r, SweepAngle = 360, QualityX = 40, QualityY = 3 },
                C(0.9f, 0.9f, 0.95f), alpha, tex, glow: 1f);
            Place(galaxy, Rest + d * 320);
            PointZ(galaxy, Vector3.Normalize(-d + 0.8f * Vector3.Normalize(tilt)));
            galaxy.Gamma = 0.6f * t + 50 * i;
            scene.Add(galaxy);
        }
    }

    /// <summary>
    /// A soft ray of light from <paramref name="from"/> to <paramref name="to"/>: a strip with a blurred edge, turned
    /// round its length to face the camera, so it never shows a hard rim or an end cap.
    /// </summary>
    private void Ray(string name, Vector3 from, Vector3 to, float width, Rgba colour, float alpha, float glow)
    {
        var d = to - from;
        float len = d.Length();
        var y = d / len;
        var toCam = CameraEye() - (from + to) / 2;
        var z = toCam - Vector3.Dot(toCam, y) * y;
        z = z.LengthSquared() > 1e-8f ? Vector3.Normalize(z) : Vector3.Normalize(Vector3.Cross(y, Vector3.UnitX));
        var strip = Glow(new RectangleElement(name) { SizeX = width, SizeY = len }, colour, alpha, "Luc.png", glow);
        Place(strip, (from + to) / 2);
        Orient(strip, Vector3.Cross(y, z), y, z, name);
        scene.Add(strip);
    }

    private void Quasar()
    {
        // a brilliant point with its disk, and two jets shooting out of its poles; gone while the memories float
        // round him (through their veils its jet looked like a rod right in front of the camera)
        float shown = 1 - Window(t, CutMemory1 - 1.2f, CutMemory1 - 0.2f, MemoriesGone, MemoriesGone + 1.5f);
        if (shown <= 0) return;
        var p = new Vector3(-110, -25, 95);
        var axis = Vector3.Normalize(new Vector3(0.3f, 1f, 0.2f));
        // all of it soft: a glow facing the camera for the core, a hazy disk, and the jets as blurred rays
        var core = Glow(new DiskElement("KvazarJadro") { InnerRadius = 0, OuterRadius = 9, SweepAngle = 360, QualityX = 30, QualityY = 2 },
            C(0.95f, 0.97f, 1f), 0.8f * shown, "Svit.png", glow: 2.5f + 0.6f * Wave(t, 0.9f));
        Place(core, p);
        PointZ(core, Vector3.Normalize(CameraEye() - p));
        scene.Add(core);
        var disk = Glow(new DiskElement("KvazarDisk") { InnerRadius = 0, OuterRadius = 20, SweepAngle = 360, QualityX = 40, QualityY = 3, Gamma = 40 * t },
            C(1f, 0.9f, 0.8f), 0.7f * shown, "Akrecia.png", glow: 1.6f);
        Place(disk, p);
        PointZ(disk, axis);
        scene.Add(disk);
        for (int k = 0; k < 2; k++)
            Ray($"KvazarPrud{k}", p, p + (k == 0 ? axis : -axis) * 95, 20, C(0.6f, 0.8f, 1f), (0.22f + 0.05f * Wave(t, 1.3f, 0.5f * k)) * shown, 1f);
    }

    // ================================================================== the tunnel's mouth

    /// <summary>The tunnel trailing off behind the mouth, winding wider and wider into the nebulae, far out of sight.</summary>
    private static Vector3 TrailCenter(float s, float t)
    {
        // near the mouth along -X, winding a little
        float k = Smooth(0, 6, s);
        var near = new Vector3(-s, 1.2f * MathF.Sin(0.12f * s + 0.4f * t) * k, 2.5f * MathF.Sin(0.08f * s - 0.3f * t) * k);
        // further on, in the opening shot's own directions: away from its camera, off to the left and down towards the picture's corner (straight away, the
        // bright mouth and the tube's near part would hide it), in wide S-bends that grow with the distance, so perspective keeps them apart on the
        // screen like a road winding to the horizon. Their phase follows the distance's logarithm, so each bend turns
        // about as much on the screen, near or far, and the tube is equally steep all along
        // past the loop it leaves the corner up and to the left, so that its end, a thread, stays in view
        float g = Smooth(110, TrailEnd, s);
        var far = TrailAway * s
                + TrailLeft * (s * (0.55f + 0.35f * g + 0.22f * (1 - 0.6f * g) * MathF.Sin(4 * MathF.Log(1 + s) + 0.3f * t)))
                - Vector3.UnitY * (s * (0.38f - 0.5f * g + 0.08f * MathF.Cos(4 * MathF.Log(1 + s) + 0.3f * t)));
        return Vector3.Lerp(near, far, Smooth(12, 60, s));
    }

    /// <summary>The opening shot's line of sight (from its camera to its first target) and its left.</summary>
    private static readonly Vector3 TrailAway = Vector3.Normalize(new Vector3(3, 0.3f, 0) - new Vector3(15, 2.5f, 7.5f)),
        TrailLeft = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, TrailAway));
    private static float TrailRadius(float s, float t) => 2.5f * (1 + 0.1f * MathF.Sin(0.5f * s - 2 * t));

    /// <summary>Its near part, smooth tube meshes with the paintings.</summary>
    private static readonly Tunnel Trail = new() { Center = TrailCenter, Radius = TrailRadius, Segment = 2f };

    /// <summary>Its far part, in longer segments: from afar only the swirling lining, as cones.</summary>
    private static readonly Tunnel TrailFar = new() { Center = TrailCenter, Radius = TrailRadius, Segment = 3f, Axis = TrailAway };

    /// <summary>Where the near part ends and the far part goes on, and where the far part ends (inside the sky sphere).</summary>
    private const float TrailNear = 40, TrailEnd = 360;

    /// <summary>The far part's lining, its glow fading a little with the distance.</summary>
    private static readonly Tunnel.Layer[] FarWalls =
    [
        new("TunelDial", 1.25f, _ => "TunelSen.png", i => Mul(C(1f, 0.94f, 1f), 1 - 0.5f * Smooth(TrailNear, TrailEnd, i * 3f)), SpinPerSecond: -24, Glow: 1.2f),
    ];

    private void Tube()
    {
        // it spits them out, then shrinks back into itself and is gone
        float close = 1 - Smooth(6, 10, t);
        if (close <= 0) return;
        Trail.Build(scene, t, 0, TrailNear, Warp.WallsOutside, _ => close, sMin: 0, sMax: TrailNear);
        // the far part narrows to a thread towards its end, so that it melts into the distance
        TrailFar.Build(scene, t, TrailNear, TrailEnd, FarWalls, s => close * (1 - 0.92f * Smooth(140, TrailEnd, s)), sMin: TrailNear, sMax: TrailEnd);
        // a glowing collar round the mouth hides the ends of the wall's pictures
        var collar = Glow(new TorusElement("UstaObruc") { TubeRadius = 0.55f * close, RingRadius = Trail.Radius(0, t) * 1.12f * close, QualityX = 12, QualityY = 40 },
            C(1f, 1f, 1f), 1f, "TunelSen.png", glow: 1.5f);
        Place(collar, Mouth);
        PointZ(collar, Vector3.UnitX);
        collar.Gamma = 30 * t;
        scene.Add(collar);
        // the bright mouth
        var light = Glow(new DiskElement("UstaSvetlo") { InnerRadius = 0, OuterRadius = 2.6f * close, SweepAngle = 360, QualityX = 30, QualityY = 2 },
            C(1f, 0.98f, 0.95f), 0.9f * close, "Portal.bmp", glow: 3);
        Place(light, Mouth + new Vector3(-0.4f, 0, 0));
        PointZ(light, Vector3.UnitX);
        scene.Add(light);
    }

    // ================================================================== the two of them

    /// <summary>The astronaut's middle at <paramref name="t"/>.</summary>
    internal static Vector3 HeroAt(float t)
    {
        if (t < CutReveal)
        {
            float u = t / CutReveal;
            return Kit.Lerp(Mouth + new Vector3(-1, 0, 0), Rest, 1 - MathF.Pow(1 - u, 2.5f)) + new Vector3(0, 0.6f * MathF.Sin(MathF.PI * u), 0);
        }
        var drift = Rest + new Vector3(0.12f * (t - CutReveal), 0.15f * MathF.Sin(0.4f * (t - CutReveal)), 0);
        if (t < CutWay) return drift;
        var from = Rest + new Vector3(0.12f * (CutWay - CutReveal), 0.15f * MathF.Sin(0.4f * (CutWay - CutReveal)), 0);
        return Kit.Lerp(from, Way, MathF.Pow(Clamp01((t - CutWay) / (Duration - CutWay - 0.2f)), 2.4f));
    }

    /// <summary>Which way he faces: out of the tunnel, to the dancer, up to the creator, at his memories, to the way on.</summary>
    private static Vector3 FrontAt(float t)
    {
        var f = Vector3.UnitX;
        f = Vector3.Normalize(Kit.Lerp(f, Flat(Dir(Rest, DancerChest)), Smooth(4.6f, 7.5f, t)));
        f = Vector3.Normalize(Kit.Lerp(f, Flat(Dir(Rest, CreatorHead)), Smooth(9.6f, 11.8f, t)));
        f = Vector3.Normalize(Kit.Lerp(f, Flat(MemoryDir), Smooth(12.6f, 13.6f, t)));
        f = Vector3.Normalize(Kit.Lerp(f, Flat(Dir(Rest, Way)), Smooth(23.4f, 25f, t)));
        return f;
    }

    private static Vector3 Flat(Vector3 d) => Vector3.Normalize(new Vector3(d.X, 0, d.Z));

    private static Vector3 Right(Vector3 front) => Vector3.Normalize(Vector3.Cross(front, Vector3.UnitY));

    private Vector3 critter;

    private void Pair()
    {
        hero = HeroAt(t);
        front = FrontAt(t);
        float u = Clamp01(t / CutReveal);
        float somersault = 720 * (1 - (1 - u) * (1 - u));
        var p = Riders.Float(t, 0.7f * (1 - Smooth(2, 4.5f, t)) + 0.5f * Smooth(CutWay + 1, Duration, t));
        // he looks up at the dancer, then at the creator, and around at the ring of memories
        p.HeadPitch = -14 * Window(t, 4.6f, 6, 9.2f, 9.8f) - 26 * Window(t, 9.6f, 10.8f, 12.6f, 13.4f) - 8 * Window(t, 13.4f, 14, 22.5f, 23.5f);
        p.HeadYaw = 35 * MathF.Sin(0.9f * (t - CutMemory2)) * Window(t, CutMemory2 + 0.2f, CutMemory2 + 0.8f, CutMemory3 - 0.6f, CutMemory3);
        // he reaches out to the sun of his memory
        float touch = Window(t, 21, 22, 23.1f, 23.6f);
        p.SwingR = Kit.Lerp(p.SwingR, -75, touch);
        p.AbdR = Kit.Lerp(p.AbdR, -15, touch);
        head = Riders.Astronaut(scene, hero, Vector3.UnitY, front, somersault, 0, p, t);
        ((CameraElement)head.FindChild("KamPrilba")!).Far = Far;

        // the creature beside him; at the end it stays, and bounces a farewell
        float cu = Clamp01(t / (CutReveal - 0.4f));
        var side = Rest + new Vector3(-0.6f, 1.1f, 1.6f) + new Vector3(0.1f * MathF.Sin(0.5f * t), 0.12f * MathF.Sin(0.7f * t), 0);
        critter = Kit.Lerp(Mouth + new Vector3(-0.6f, 0.2f, 0.3f), side, 1 - MathF.Pow(1 - cu, 2.5f)) + new Vector3(0, 0.25f * MathF.Abs(MathF.Sin(MathF.PI * (t - 24) / 0.9f)) * Smooth(24, 25, t), 0);
        var look = Kit.Lerp(Kit.Lerp(Dir(critter, DancerChest), Dir(critter, hero), Smooth(12, 13, t)), Dir(critter, Way), Smooth(CutWay, CutWay + 1, t) * (1 - Smooth(27, 28, t)));
        Riders.Creature(scene, critter, Vector3.UnitY, Flat(Kit.Lerp(look, Dir(critter, hero), Smooth(27, 28, t))), 1080 * (1 - (1 - cu) * (1 - cu)), t,
            happy: 0.5f + 0.5f * Smooth(24, 25, t), stalks: -20 * Window(t, 5, 6, 12, 13) + 15 * Wave(t, 0.9f) * Smooth(24, 25, t), glow: 0.7f, light: 0.6f);
    }

    private void Lights()
    {
        // the fire of the dancer's ring warms one side, the creator's light cools the other
        scene.Add(Light("SvetloOhen", Rest + Dir(Rest, DancerChest) * 30, C(1f, 0.72f, 0.45f), ambient: C(0.12f, 0.1f, 0.16f)));
        scene.Add(Light("SvetloStvoritel", Rest + Dir(Rest, CreatorHead) * 30, C(0.55f, 0.6f, 0.85f)));
        // the light of the memories
        float flash = Flashes.Select(f => Window(t, f - 0.05f, f + 0.08f, f + 0.15f, f + 1f)).Max();
        float sun = Window(t, CutMemory3, CutMemory3 + 1.5f, 23.2f, 23.8f);
        scene.Add(Light("SvetloSpomienka", MemorySpot(2), Mul(C(1f, 0.85f, 0.65f), 0.8f * flash + 1.6f * sun), linear: 0.15f));
        // the mouth of the tunnel lights them as they come out
        if (t < 11)
            scene.Add(Light("SvetloUsta", Mouth + new Vector3(1.5f, 0, 0), Mul(C(0.95f, 0.9f, 1f), 1.5f * (1 - Smooth(6, 10, t))), linear: 0.2f));
    }

    // ================================================================== the figures

    // The figures are nebulae in their shapes (see Apparitions): a picture each, facing the astronaut, whose texture
    // morphs from pose to pose; behind it an echo of an earlier pose, larger and fainter, so the gas seems to trail.

    /// <summary>How far the figures have condensed out of the sky.</summary>
    private float Appear => Smooth(1.5f, 5.5f, t);

    /// <summary>A key state's pose: one every half second (a key state between them keeps the pose before it).</summary>
    private int Step => (int)MathF.Floor(t / 0.5f + 1e-3f);

    private void Dancer()
    {
        var (center, half) = Apparitions.DancerFrame;
        var (x, y, z) = Apparitions.Axes(center);
        float breath = 1 + 0.015f * Wave(t, 6f);
        // he is a dark shadow: the sky brightens behind him, a soft violet glow and a turning nebula, so that he
        // stands out against it
        foreach (var (name, tex, size, alpha, spin, colour) in new[]
        {
            ("SivaZiara", "Svit.png", 1.7f, 0.5f, 0f, C(0.5f, 0.45f, 0.9f)),
            ("SivaHmlovina", "Hmla2.png", 1.5f, 0.4f, 2f, C(0.8f, 0.78f, 0.95f)),
        })
        {
            var glow = Glow(new DiskElement(name) { InnerRadius = 0, OuterRadius = half * size, SweepAngle = 360, QualityX = 40, QualityY = 3 },
                colour, alpha * Appear, tex, glow: 1.3f);
            Place(glow, center - z * 25);
            PointZ(glow, z);
            glow.Gamma = spin * t;
            scene.Add(glow);
        }
        Apparition("SivaOzvena", center - z * 8, x, y, 2 * half * 1.14f * breath, Apparitions.DancerTexture(Step - 3), 0.2f * Appear);
        Apparition("Siva", center, x, y, 2 * half * breath, Apparitions.DancerTexture(Step), 0.95f * Appear);
        // the third eye opens, towards the way on: a glow on the picture where the eye is
        float eye = Smooth(CutWay - 0.5f, CutWay + 1, t);
        if (t > CutWay - 1)
        {
            var figure = Apparitions.Dancer(Step * Apparitions.DanceStep);
            var spot = OnPicture(World(figure.Descendants().First(e => e.Name == "SivaTretieOko")), center, z) + z * 2;
            var glow = Glow(new DiskElement("SivaTretieOko") { InnerRadius = 0, OuterRadius = 0.5f + 5 * eye, SweepAngle = 360, QualityX = 24, QualityY = 2 },
                C(1f, 0.8f, 0.5f), eye, "Svit.png", glow: 3);
            Place(glow, spot);
            PointZ(glow, z);
            scene.Add(glow);
        }
    }

    private void Creator()
    {
        var (center, half) = Apparitions.CreatorFrame;
        var (x, y, z) = Apparitions.Axes(center);
        // resting, his eyes opening and pointing at the astronaut, then at the way on; breathing in a cosmic wind
        int state = t < 11 ? 0 : t < CutWay + 0.5f ? 1 : 2, wind = (int)MathF.Floor(t + 1e-3f);
        Apparition("StvoritelOzvena", center - z * 8, x, y, 2 * half * 1.12f, Apparitions.CreatorTexture(state, wind + 1), 0.28f * Appear);
        Apparition("Stvoritel", center, x, y, 2 * half * (1 + 0.012f * Wave(t, 7f)), Apparitions.CreatorTexture(state, wind), 0.95f * Appear);
        fingertip = OnPicture(Apparitions.CreatorTip[Math.Max(state, 1)], center, z) + z * 1.5f;
    }

    private void Apparition(string name, Vector3 at, Vector3 x, Vector3 y, float size, string texture, float alpha)
    {
        var picture = Glow(new RectangleElement(name) { SizeX = size, SizeY = size }, C(1f, 1f, 1f), alpha, texture);
        picture.TextureMorph = true;
        Place(picture, at);
        Orient(picture, x, y, Vector3.Cross(x, y), name);
        scene.Add(picture);
    }

    /// <summary>Where a point of a figure shows on its picture (seen from the astronaut).</summary>
    private static Vector3 OnPicture(Vector3 point, Vector3 center, Vector3 z)
    {
        var d = point - Apparitions.Eye;
        return Apparitions.Eye + d * (Vector3.Dot(center - Apparitions.Eye, z) / Vector3.Dot(d, z));
    }

    // ================================================================== the memories

    /// <summary>Where memory <paramref name="k"/> (0 MFK, 1 oli, 2 Slnko) shows.</summary>
    private static Vector3 MemorySpot(int k)
    {
        var f = Flat(MemoryDir);
        var r = Right(f);
        return k switch
        {
            0 => Rest + f * 6.5f - r * 1.2f + new Vector3(0, 1f, 0),
            1 => Rest - f * 3.5f + r * 1.4f + new Vector3(0, 1.4f, 0),
            _ => Rest + f * 7.5f + r * 1.5f + new Vector3(0, 1.4f, 0),
        };
    }

    private void Beams()
    {
        // at each flash a ray of light from the creator's finger to where the memory appears
        for (int k = 0; k < 3; k++)
        {
            // (not to the memory behind him: that ray would pass right by the camera in front of him)
            if (k == 1) continue;
            float f = Flashes[k], a = Window(t, f - 0.1f, f, f + 0.25f, f + 0.9f);
            if (t < f - 0.25f || t > f + 1.1f) continue;
            Ray($"Luc{k}", fingertip, MemorySpot(k), 2.4f, C(1f, 0.95f, 0.85f), 0.6f * a, 2);
        }
        // and then a ray from his finger to the way on
        if (t > CutWay + 0.5f && t < CutDrawn + 1)
        {
            float a = Window(t, CutWay + 0.8f, CutWay + 1.8f, CutDrawn - 0.5f, CutDrawn + 0.8f);
            var d = Vector3.Normalize(Way - fingertip);
            Ray("LucCesta", fingertip, Way - d * 2, 3.5f, C(1f, 0.92f, 0.8f), 0.5f * a, 2);
        }
    }

    // The memories come over him as a swarm of veils: pictures with soft edges, see-through, all round him at
    // different distances, drifting and rippling, so that he floats among them and the sky still shows through. The
    // memory of the moment stands large in front of him. Every veil morphs from picture to picture of its memory; at
    // each flash they turn into the next memory one after another, not all at once.

    private const float MemoriesGone = 23.2f;

    /// <summary>Which memory a veil shows at <paramref name="t"/>, turning <paramref name="delay"/> seconds after the flash.</summary>
    private static int MemoryOf(float t, float delay) => t >= CutMemory3 + delay ? 2 : t >= CutMemory2 + delay ? 1 : 0;

    /// <summary>The picture of memory <paramref name="k"/> that veil <paramref name="j"/> shows: the next one every second.</summary>
    private string Take(int k, int j)
    {
        var takes = Pictures.Memories[k];
        return takes[((int)MathF.Floor(t + 1e-3f) + j) % takes.Length];
    }

    private void Memories()
    {
        if (t < CutMemory1 - 0.25f || t > MemoriesGone + 1.2f) return;
        var eye = ShotEye(t);
        var f = Flat(MemoryDir);
        var veils = new List<Element>();

        // the memory of the moment, large in front of him (at the flash it unfolds)
        (string Name, Vector3 Facing, float Size, float From, float To)[] main =
        [
            ("SpomienkaHory", -f, 9.5f, CutMemory1, CutMemory2),
            ("SpomienkaOli", f, 8f, CutMemory2, CutMemory3),
            ("SpomienkaSlnko", -f, 8.5f, CutMemory3, MemoriesGone + 0.3f),
        ];
        for (int k = 0; k < 3; k++)
        {
            var (name, facing, size, from, to) = main[k];
            if (t < from - 0.25f || t > to + 0.8f) continue;
            float on = Window(t, from, from + 0.6f, to - 0.2f, to + 0.6f);
            float glow = k == 2 ? 1 + 0.8f * Smooth(21.5f, 23.2f, t) : 1;
            veils.Add(Canvas(name, MemorySpot(k), facing, size * (0.4f + 0.6f * on), size * (0.4f + 0.6f * on), Take(k, 0), 0.62f * on, 0.4f, k, 6 * Wave(t, 7f), glow));
            if (k == 2)
            {
                // and the sunset becomes a sun: a soft light grows behind it
                var light = Glow(new DiskElement("SpomienkaSlnkoKruh") { InnerRadius = 0, OuterRadius = 0.2f + 7 * on, SweepAngle = 360, QualityX = 40, QualityY = 3 },
                    C(1f, 0.8f, 0.55f), 0.45f * on, "Svit.png", glow: 1.5f + 1.5f * Smooth(22, 23.2f, t));
                Place(light, MemorySpot(2) - f * 0.4f);
                PointZ(light, -f);
                veils.Add(light);
            }
        }

        // the swarm all round him
        var middle = hero + new Vector3(0, 0.6f, 0);
        for (int j = 0; j < 14; j++)
        {
            float on = Window(t, CutMemory1 + 0.12f * j, CutMemory1 + 0.9f + 0.12f * j, MemoriesGone - 0.1f * (j % 5), MemoriesGone + 0.8f);
            float y = 1 - 2 * (j + 0.5f) / 14, rr = MathF.Sqrt(1 - y * y);
            float phi = j * 2.39996f + (0.1f + 0.06f * Rnd(j, 1411)) * (t - CutMemory1) * (j % 2 == 0 ? 1 : -1);
            var dir = Vector3.Normalize(new Vector3(rr * MathF.Cos(phi), 0.55f * y, rr * MathF.Sin(phi)));
            float dist = 5.5f + 4.5f * Rnd(j, 1412) + 0.6f * Wave(t, 7 + 3 * Rnd(j, 1413), Rnd(j, 1414));
            var at = middle + dir * dist;
            // never right in front of the lens
            var away = at - eye;
            if (away.Length() < 3.2f) at = eye + Vector3.Normalize(away) * 3.2f;
            float size = (4.5f + 3.5f * Rnd(j, 1415)) * (0.4f + 0.6f * on);
            veils.Add(Canvas($"SpomienkaRoj{j}", at, middle - at, size, size, Take(MemoryOf(t, 0.5f * (j % 4)), j), 0.5f * on, 0.5f, j, 12 * MathF.Sin(0.4f * t + j), 1f));
        }

        // see-through, so drawn from the farthest to the nearest
        foreach (var veil in veils.OrderByDescending(v => Vector3.Distance(Pos(v), eye)))
            scene.Add(veil);
    }

    /// <summary>
    /// A memory picture on a rippling sheet (a Bezier patch) at <paramref name="center"/>, facing <paramref name="facing"/>
    /// (towards the viewer), turned by <paramref name="roll"/> degrees in its plane; its picture morphs into the next.
    /// </summary>
    private GroupElement Canvas(string name, Vector3 center, Vector3 facing, float w, float h, string tex, float alpha, float ripple, float phase, float roll, float glow = 1.1f)
    {
        var frame = new GroupElement(name);
        Place(frame, center);
        var z = -Vector3.Normalize(facing);
        var x0 = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z));
        var y0 = Vector3.Cross(z, x0);
        float c = MathF.Cos(roll * Deg), s = MathF.Sin(roll * Deg);
        var x = c * x0 + s * y0;
        var y = -s * x0 + c * y0;
        var turn = new GroupElement(name + "Os");
        Orient(turn, x, y, z, name);
        // the sheet in its own plane, rippling in two waves; the picture's top at +Y, its face towards -Z (the viewer).
        // A Bezier patch takes the texture's across (s) along its second direction and its height (t) along its
        // first, so the second runs across the picture as the viewer sees it (towards -X) and the first up it.
        var sheet = Mesh(name + "Plachta", 4, 5, (i, j) =>
        {
            float up = i / 3f, across = j / 4f;
            float dz = ripple * (MathF.Sin(2.6f * t + 5 * across + phase) * 0.6f + MathF.Sin(1.7f * t + 4 * up + 2 * phase) * 0.4f);
            return new Vector3((0.5f - across) * w, (up - 0.5f) * h, dz);
        }, grid: 12);
        var veil = Glow(sheet, C(1f, 1f, 1f), alpha, tex, glow);
        veil.TextureMorph = true;
        turn.Add(veil);
        frame.Add(turn);
        return frame;
    }
    // ================================================================== the way on

    private void Opening()
    {
        // a dark swirl opening below the dancer's pointing hand, rimmed with violet light; motes drawn into it
        float open = Smooth(CutWay, CutWay + 2, t);
        if (t < CutWay - 0.5f) return;
        var toHim = Dir(Way, Rest);
        var group = new GroupElement("Vstup");
        Place(group, Way);
        // all soft, like smoke: a violet glow behind, then swirls of smoke round a dark hole, turning against each
        // other, from the farthest to the nearest (each is see-through)
        (string Name, string Tex, float R, float Back, float Spin, float Alpha, float Glow, Rgba Colour)[] layers =
        [
            ("VstupZiara", "Svit.png", 6.5f, 0.6f, 0, 0.45f, 1.2f, C(0.6f, 0.45f, 0.95f)),
            ("VstupDym", "Vir2.png", 4.6f, 0.4f, 50, 0.55f, 1f, C(0.85f, 0.75f, 0.9f)),
            ("VstupVir", "Vir1.png", 3.6f, 0.2f, -80, 0.7f, 1.1f, C(0.9f, 0.8f, 0.95f)),
            ("VstupTma", "Vir2.png", 2.4f, 0f, 120, 0.8f, 0.8f, C(0.75f, 0.65f, 0.9f)),
        ];
        foreach (var (name, tex, r, back, spin, alpha, glow, colour) in layers)
        {
            var disk = Glow(new DiskElement(name) { InnerRadius = 0, OuterRadius = 0.05f + r * open, SweepAngle = 360, QualityX = 40, QualityY = 3 },
                colour, alpha, tex, glow);
            Place(disk, toHim * -back);
            PointZ(disk, toHim);
            disk.Gamma = spin * t;
            group.Add(disk);
        }
        scene.Add(group);
        for (int j = 0; j < 14; j++)
        {
            float start = CutWay + 6 * Rnd(j, 1301), k = Smooth(start, start + 2.2f, t);
            if (t < start - 0.3f) continue;
            float r = (3 + 3 * Rnd(j, 1302)) * (1 - k) + 0.1f, a = (360 * Rnd(j, 1303) + 400 * k) * Deg;
            var x = Vector3.Normalize(Vector3.Cross(toHim, Vector3.UnitY));
            var y = Vector3.Cross(x, toHim);
            var mote = Glow(new SphereElement($"VstupIskra{j}") { Radius = 0.05f + 0.04f * Rnd(j, 1304), QualityX = 8, QualityY = 6 },
                j % 2 == 0 ? C(0.8f, 0.6f, 1f) : C(0.6f, 0.9f, 1f), Smooth(start - 0.3f, start + 0.2f, t), glow: 2.5f);
            Place(mote, Way + toHim * (2 * (1 - k)) + r * (MathF.Cos(a) * x + MathF.Sin(a) * y));
            scene.Add(mote);
        }
    }

    // ================================================================== cameras

    /// <summary>Where the active camera is at <paramref name="t"/> (helmet aside).</summary>
    private static Vector3 ShotEye(float t)
    {
        var h = HeroAt(t);
        var f = FrontAt(t);
        var r = Right(f);
        return t switch
        {
            < CutReveal => Kit.Lerp(new Vector3(15, 2.5f, 7.5f), new Vector3(16, 2.2f, 8.2f), Smooth(0, CutReveal, t)),
            < CutLook => h + Kit.Lerp(new Vector3(-3.2f, -2.4f, 3.4f), new Vector3(-3.8f, -1.6f, 4.6f), Smooth(CutReveal, CutLook, t)),
            < CutMemory1 => h + new Vector3(0, 0.75f, 0),
            < CutMemory2 => h - r * 1.2f + new Vector3(0, 0.8f, 0) - f * 2.6f,
            < CutMemory3 => h + f * Kit.Lerp(8.5f, 10.5f, Smooth(CutMemory2, CutMemory3, t)) - r * 1.5f + new Vector3(0, 1.8f, 0),
            < CutWay => h + r * 2.8f - f * 2.8f + new Vector3(0, 0.5f, 0),
            < CutDrawn => h - f * 7.5f - r * 4f + new Vector3(0, 3.2f, 0),
            _ => h - f * 2.6f + new Vector3(0, 0.9f, 0) - r * 0.4f,
        };
    }

    private void Cameras()
    {
        var helmet = (CameraElement)head.FindChild("KamPrilba")!;
        CameraElement active = helmet;

        CameraElement Add(string name, Vector3 target, float fov, float t0, float t1)
        {
            var cam = new CameraElement(name) { FieldOfView = fov, Far = Far };
            float tt = Math.Clamp(t, t0, t1 - 0.01f);
            Place(cam, ShotEye(tt) + (HeroAt(t) - HeroAt(tt)));
            Aim(cam, target);
            scene.Add(cam);
            if (t >= t0 && t < t1) active = cam;
            return cam;
        }
        bool Near(float t0, float t1) => t >= t0 - 0.5f && t <= t1 + 0.5f;

        // 0 .. 4.5 the mouth spits them out towards the camera
        if (Near(0, CutReveal))
            Add("KamVyvrh", Kit.Lerp(new Vector3(3, 0.3f, 0), Rest + new Vector3(-1.5f, 0.5f, 0), Smooth(0.5f, CutReveal, t)), 58, 0, CutReveal);
        // 4.5 .. 9.5 below and behind him: the dancer fills the sky, whole, from his flame to the lotus under his foot
        if (Near(CutReveal, CutLook))
            Add("KamZjavenie", Kit.Lerp(hero + new Vector3(3, 3, -2), Apparitions.DancerFrame.Center, 0.55f + 0.45f * Smooth(4.5f, 8f, t)), 74 - 6 * Smooth(4.5f, 8f, t), CutReveal, CutLook);
        // 9.5 .. 13 first person: the creator's face looms; he opens his eyes and points
        // 13 .. 16.5 over his shoulder: the first flash, the mountains
        if (Near(CutMemory1, CutMemory2))
            Add("KamSpomienka", Kit.Lerp(MemorySpot(0), Kit.Lerp(MemorySpot(0), CreatorHead, 0.15f), 0.3f), 56, CutMemory1, CutMemory2);
        // 16.5 .. 20 in front of him: the mountain memory, all round him
        if (Near(CutMemory2, CutMemory3))
            Add("KamKruh", hero + new Vector3(0, 0.8f, 0), 60, CutMemory2, CutMemory3);
        // 20 .. 23.5 beside him: the sunset turns into a sun
        if (Near(CutMemory3, CutWay))
            Add("KamSlnko", Kit.Lerp(hero, MemorySpot(2), 0.62f) + new Vector3(0, 0.2f, 0), 58, CutMemory3, CutWay);
        // 23.5 .. 28.5 wide, behind him: the way on opens below the dancer's hand; the creature stays
        if (Near(CutWay, CutDrawn))
            Add("KamSmer", Kit.Lerp(Kit.Lerp(hero, Way, 0.5f), Kit.Lerp(DancerChest, CreatorHead, 0.5f), 0.1f), 72, CutWay, CutDrawn);
        // 28.5 .. 31.5 close behind him: it draws him in, and the dark
        if (t >= CutDrawn - 0.5f)
            Add("KamVtah", Kit.Lerp(Way, hero, 0.2f), 56, CutDrawn, 99);
        scene.SetActiveCamera(active);
    }
}

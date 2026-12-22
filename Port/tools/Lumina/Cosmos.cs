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
    private static readonly Vector3 Mouth = Vector3.Zero, Rest = new(11, 0.5f, 0);

    private static readonly Vector3 DancerAt = new(68, -34, -46), CreatorAt = new(52, -22, 48);
    private const float DancerScale = 28, CreatorScale = 30;

    private static readonly Vector3 DancerChest = DancerAt + new Vector3(0, 1.45f * DancerScale, 0);
    private static readonly Vector3 CreatorHead = CreatorAt + new Vector3(0, 1.62f * CreatorScale, 0);

    /// <summary>The way on: the dark opening the dancer and the creator show him.</summary>
    private static readonly Vector3 Way = Rest + new Vector3(6, -2.5f, -6);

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
        Planetoid();
        // then the far translucent things, the figures, the memories, near things last
        Nebulae();
        Galaxies();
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
        float white = Flashes.Select(f => Window(t, f - 0.05f, f + 0.08f, f + 0.12f, f + (f == 23.2f ? 0.9f : 0.5f))).Max();
        bool nearFlash = Flashes.Any(f => t > f - 0.25f && t < f + 1.1f);
        if (t < 1.2f) Riders.Veil(scene, cam, 1 - Smooth(0, 0.7f, t), C(1f, 0.98f, 0.96f));
        else if (nearFlash) Riders.Veil(scene, cam, 0.85f * white, C(1f, 0.97f, 0.92f));
        else if (t > 30.2f) Riders.Veil(scene, cam, Smooth(30.6f, 31.45f, t), C(0f, 0f, 0f));
    }

    // ================================================================== the sky

    private void Sky()
    {
        // the dreamy sky with its stars travels with the camera, like the opening's
        var sky = Glow(new SphereElement("VesmirObloha") { Radius = 380, QualityX = 48, QualityY = 24, Alpha = -90, Beta = 30 }, C(0.8f, 0.8f, 0.85f), tex: "Vesmir.bmp");
        Place(sky, CameraEye());
        scene.Add(sky);
        var stars = new GroupElement("VesmirHviezdy");
        Place(stars, CameraEye());
        for (int i = 0; i < 60; i++)
        {
            float z = Rnd(i, 1101) * 2 - 1, phi = Rnd(i, 1102) * MathF.PI * 2, rr = MathF.Sqrt(1 - z * z);
            var d = new Vector3(rr * MathF.Cos(phi), z, rr * MathF.Sin(phi));
            float size = 0.7f + 1.3f * Rnd(i, 1103), twinkle = 0.65f + 0.35f * Wave(t, 1.5f + 2 * Rnd(i, 1104), Rnd(i, 1105));
            Rgba tint = (i % 4) switch { 0 => C(1f, 0.9f, 0.8f), 1 => C(0.8f, 0.9f, 1f), 2 => C(1f, 0.8f, 0.95f), _ => C(1f, 1f, 1f) };
            var star = Glow(new SphereElement($"VesmirHviezda{i}") { Radius = size, QualityX = 6, QualityY = 4 }, Mul(tint, twinkle), glow: 2.5f);
            Place(star, d * 330);
            stars.Add(star);
        }
        scene.Add(stars);
    }

    /// <summary>Where the active camera will be (the sky is placed before the cameras are made).</summary>
    private Vector3 CameraEye() => ShotEye(t);

    private void Nebulae()
    {
        // glowing clouds of gas facing the place, far off; the sky's own nebulae lie behind them
        Rgba[] tints = [C(1f, 0.55f, 0.85f), C(0.45f, 0.85f, 1f), C(0.7f, 0.5f, 1f), C(1f, 0.75f, 0.45f), C(0.55f, 1f, 0.8f)];
        for (int i = 0; i < 16; i++)
        {
            float z = Rnd(i, 1111) * 1.6f - 0.8f, phi = Rnd(i, 1112) * MathF.PI * 2, rr = MathF.Sqrt(1 - z * z);
            var d = new Vector3(rr * MathF.Cos(phi), z, rr * MathF.Sin(phi));
            float dist = 170 + 120 * Rnd(i, 1113), size = 35 + 40 * Rnd(i, 1114);
            var p = Rest + d * dist;
            var cloud = Glow(new DiskElement($"Hmlovina{i}") { InnerRadius = 0, OuterRadius = size, SweepAngle = 360, QualityX = 24, QualityY = 2, Gamma = 360 * Rnd(i, 1115) + 3 * t },
                tints[i % tints.Length], 0.22f + 0.12f * Rnd(i, 1116), "Mrak.bmp", glow: 1.3f);
            Place(cloud, p);
            PointZ(cloud, -d);
            scene.Add(cloud);
        }
    }

    private void Galaxies()
    {
        (Vector3 P, Vector3 N, float R, float Spin)[] all =
        [
            (new(-150, 70, -160), Vector3.Normalize(new Vector3(0.5f, 0.6f, 0.6f)), 55, 2.5f),
            (new(160, 90, 120), Vector3.Normalize(new Vector3(-0.3f, -0.9f, -0.2f)), 70, -2f),
            (new(-60, -120, 190), Vector3.Normalize(new Vector3(0.2f, 0.7f, -0.7f)), 45, 3f),
            (new(220, 20, -150), Vector3.Normalize(new Vector3(-0.9f, 0.2f, 0.4f)), 40, -3f),
        ];
        for (int i = 0; i < all.Length; i++)
        {
            var (p, n, r, spin) = all[i];
            var g = Glow(new DiskElement($"Galaxia{i}") { InnerRadius = 0, OuterRadius = r, SweepAngle = 360, QualityX = 40, QualityY = 3 },
                C(1f, 1f, 1f), 0.95f, "Galaxia.bmp", glow: 1.6f);
            Place(g, p);
            PointZ(g, n);
            g.Gamma = spin * t + 50 * i;
            scene.Add(g);
            var core = Glow(new SphereElement($"GalaxiaJadro{i}") { Radius = r * 0.05f, QualityX = 10, QualityY = 6 }, C(1f, 0.92f, 0.8f), glow: 4);
            Place(core, p);
            scene.Add(core);
        }
    }

    private void Quasar()
    {
        // a brilliant point with its disk, and two jets shooting out of its poles
        var p = new Vector3(-110, -25, 95);
        var axis = Vector3.Normalize(new Vector3(0.3f, 1f, 0.2f));
        var core = Glow(new SphereElement("KvazarJadro") { Radius = 2.2f, QualityX = 14, QualityY = 10 }, C(0.95f, 0.97f, 1f), glow: 6 + 1.5f * Wave(t, 0.9f));
        Place(core, p);
        scene.Add(core);
        var disk = Glow(new DiskElement("KvazarDisk") { InnerRadius = 0, OuterRadius = 14, SweepAngle = 360, QualityX = 40, QualityY = 3, Gamma = 40 * t },
            C(1f, 0.9f, 0.8f), 0.95f, "Akrecia.bmp", glow: 2.5f);
        Place(disk, p);
        PointZ(disk, axis);
        scene.Add(disk);
        for (int k = 0; k < 2; k++)
        {
            var jet = Glow(new ConeElement($"KvazarPrud{k}") { BaseRadius = 1.4f, TopRadius = 4.5f, Height = 95, QualityX = 14, QualityY = 2 },
                C(0.6f, 0.8f, 1f), 0.5f + 0.1f * Wave(t, 1.3f, 0.5f * k), "Luc.bmp", glow: 3);
            Place(jet, p);
            PointZ(jet, k == 0 ? axis : -axis);
            scene.Add(jet);
        }
    }

    // ================================================================== the tunnel's mouth

    private static readonly Tunnel Trail = new()
    {
        // the tunnel trailing off behind the mouth into the nebulae
        Center = (s, t) => new Vector3(-s, 1.2f * MathF.Sin(0.12f * s + 0.4f * t) * Smooth(0, 6, s), 2.5f * MathF.Sin(0.08f * s - 0.3f * t) * Smooth(0, 6, s)),
        Radius = (s, t) => 2.5f * (1 + 0.1f * MathF.Sin(0.5f * s - 2 * t)),
        Segment = 2f,
    };

    private static readonly string[] Paintings = ["Paint001.bmp", "Paint002.bmp", "Paint006.bmp", "Paint016.bmp"];

    private void Tube()
    {
        // it spits them out, then shrinks back into itself and is gone
        float close = 1 - Smooth(6, 10, t);
        if (close <= 0) return;
        Trail.Build(scene, t, 0, 40,
        [
            new("TunelMalba", 1f, i => Paintings[(i + i / 6) % 4], _ => C(0.97f, 0.95f, 1f), SpinPerSecond: 16, Panels: 6),
            new("TunelSen", 1.25f, _ => "Snivy.bmp", _ => C(0.85f, 0.8f, 0.9f), SpinPerSecond: -24),
        ], s => close * (1 - 0.6f * Smooth(10, 40, s)), sMin: 0, sMax: 40);
        // the bright mouth
        var light = Glow(new DiskElement("UstaSvetlo") { InnerRadius = 0, OuterRadius = 2.6f * close, SweepAngle = 360, QualityX = 30, QualityY = 2 },
            C(1f, 0.98f, 0.95f), 0.9f * close, "Portal.bmp", glow: 3);
        Place(light, Mouth + new Vector3(-0.4f, 0, 0));
        PointZ(light, Vector3.UnitX);
        scene.Add(light);
    }

    // ================================================================== the two of them

    /// <summary>The astronaut's middle at <paramref name="t"/>.</summary>
    private static Vector3 HeroAt(float t)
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
        scene.Add(Light("SvetloSpomienka", MemorySpot(2), Mul(C(1f, 0.85f, 0.65f), 3 * flash + 1.6f * sun), linear: 0.15f));
        // the mouth of the tunnel lights them as they come out
        if (t < 11)
            scene.Add(Light("SvetloUsta", Mouth + new Vector3(1.5f, 0, 0), Mul(C(0.95f, 0.9f, 1f), 1.5f * (1 - Smooth(6, 10, t))), linear: 0.2f));
    }

    // ================================================================== the figures

    private void Dancer()
    {
        var root = new GroupElement("Siva");
        Place(root, DancerAt);
        var turn = new GroupElement("SivaSmer") { Beta = MathF.Atan2(Rest.X - DancerAt.X, Rest.Z - DancerAt.Z) / Deg + 12 * Wave(t, 9f) };
        var body = new GroupElement("SivaTelo");
        Figures.Dancer(body, t, Smooth(CutWay - 0.5f, CutWay + 1, t));
        Kit.Scale(body, DancerScale);
        turn.Add(body);
        root.Add(turn);
        scene.Add(root);
    }

    private void Creator()
    {
        var root = new GroupElement("Stvoritel");
        Place(root, CreatorAt);
        var turn = new GroupElement("StvoritelSmer") { Beta = MathF.Atan2(Rest.X - CreatorAt.X, Rest.Z - CreatorAt.Z) / Deg };
        var lean = new GroupElement("StvoritelSklon") { Alpha = 14 + 2 * Wave(t, 7f) };
        var body = new GroupElement("StvoritelTelo");
        lean.Add(body);
        turn.Add(lean);
        root.Add(turn);
        scene.Add(root);
        // he points at the astronaut, then at the way on
        var target = Kit.Lerp(hero, Way, Smooth(CutWay, CutWay + 1.5f, t));
        var local = ToLocal(body, target) / CreatorScale;
        var tip = Figures.Creator(body, t, local, Smooth(10.8f, 12.4f, t), Smooth(10, 11.5f, t));
        Kit.Scale(body, CreatorScale);
        fingertip = World(body, tip * CreatorScale);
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
            float f = Flashes[k], a = Window(t, f - 0.1f, f, f + 0.25f, f + 0.9f);
            if (t < f - 0.25f || t > f + 1.1f) continue;
            var to = MemorySpot(k);
            var d = to - fingertip;
            var beam = Glow(new ConeElement($"Luc{k}") { BaseRadius = 0.25f, TopRadius = 0.9f, Height = d.Length(), QualityX = 12, QualityY = 2 },
                C(1f, 0.95f, 0.85f), 0.55f * a, "Luc.bmp", glow: 3);
            Place(beam, fingertip);
            PointZ(beam, d);
            scene.Add(beam);
        }
        // and then a ray from his finger to the way on
        if (t > CutWay + 0.5f && t < CutDrawn + 1)
        {
            float a = Window(t, CutWay + 0.8f, CutWay + 1.8f, CutDrawn - 0.5f, CutDrawn + 0.8f);
            var d = Way - fingertip;
            var beam = Glow(new ConeElement("LucCesta") { BaseRadius = 0.4f, TopRadius = 1.4f, Height = d.Length() - 2, QualityX = 12, QualityY = 2 },
                C(1f, 0.92f, 0.8f), 0.45f * a, "Luc.bmp", glow: 3);
            Place(beam, fingertip);
            PointZ(beam, d);
            scene.Add(beam);
        }
    }

    /// <summary>The first memory's surreal touch: the mountains wrapped round a little planet of their own (opaque, so it comes early).</summary>
    private void Planetoid()
    {
        float on = Window(t, CutMemory1, CutMemory1 + 0.8f, CutMemory2 - 0.2f, CutMemory2 + 0.6f);
        if (t < CutMemory1 - 0.25f || t > CutMemory2 + 0.8f) return;
        var planet = Glow(new SphereElement("SpomienkaPlaneta") { Radius = 0.05f + 1.1f * on, QualityX = 24, QualityY = 16, Alpha = -90, Beta = 40 * t },
            C(1f, 0.97f, 1f), 1, "MFK.bmp", glow: 1.1f);
        Place(planet, MemorySpot(0) + Right(Flat(MemoryDir)) * 3.4f + new Vector3(0, 1.6f + 0.2f * Wave(t, 4f), -0.5f));
        scene.Add(planet);
    }

    private void Memories()
    {
        var f = Flat(MemoryDir);

        // 1: the mountain ridge in the sun, a rippling cloud of a picture, unfolding as it comes
        float m1 = Window(t, CutMemory1, CutMemory1 + 0.6f, CutMemory2 - 0.2f, CutMemory2 + 0.6f);
        if (t > CutMemory1 - 0.25f && t < CutMemory2 + 0.8f)
            Canvas("SpomienkaHory", MemorySpot(0), -f, 7.5f * (0.3f + 0.7f * m1), 5.5f * (0.3f + 0.7f * m1), "SnMFK.bmp", 0.97f * m1, 0.45f, 0, 8 * Wave(t, 6f), 1f);

        // 2: the friend on the mountain, six times round him and once before him, circling
        float m2 = Window(t, CutMemory2, CutMemory2 + 0.6f, CutMemory3 - 0.2f, CutMemory3 + 0.6f);
        if (t > CutMemory2 - 0.25f && t < CutMemory3 + 0.8f)
        {
            Canvas("SpomienkaOli", MemorySpot(1), f, 5.6f * (0.3f + 0.7f * m2), 5.6f * (0.3f + 0.7f * m2), "SnOli.bmp", 0.97f * m2, 0.35f, 0.3f, 0, 1f);
            for (int k = 0; k < 6; k++)
            {
                float a = (30 + 60 * k + 22 * (t - CutMemory2)) * Deg;
                var dir = Vector3.Normalize(MathF.Cos(a) * f + MathF.Sin(a) * Right(f));
                var at = hero + dir * 4.2f + new Vector3(0, 0.8f + 0.8f * MathF.Sin(a * 2 + t), 0);
                Canvas($"SpomienkaOliKruh{k}", at, Vector3.Normalize(ShotEye(t) - at), 2.4f * m2, 2.4f * m2, "SnOli.bmp", 0.95f * m2, 0.3f, 0.7f * k, 15 * MathF.Sin(t + k), 1f);
            }
        }

        // 3: the sunset becomes a sun: the picture in a turning ring of fire, glowing
        float m3 = Window(t, CutMemory3, CutMemory3 + 0.6f, 23.2f, 23.9f);
        if (t > CutMemory3 - 0.25f && t < 24.1f)
        {
            var spot = MemorySpot(2);
            var halo = Glow(new DiskElement("SpomienkaSlnkoKruh") { InnerRadius = 0, OuterRadius = 0.2f + 5.2f * m3, SweepAngle = 360, QualityX = 40, QualityY = 3, Gamma = -30 * t },
                C(1f, 0.85f, 0.6f), 0.9f * m3, "OhnivyKruh.bmp", glow: 2.5f + 2 * Smooth(22, 23.2f, t));
            Place(halo, spot - f * 0.2f);
            PointZ(halo, -f);
            scene.Add(halo);
            Canvas("SpomienkaSlnko", spot, -f, 6f * (0.3f + 0.7f * m3), 6f * (0.3f + 0.7f * m3), "SnSlnko.bmp", 0.97f * m3, 0.3f, 1.1f, -12 * t, 1 + 1.5f * Smooth(21.5f, 23.2f, t));
        }
    }

    /// <summary>
    /// A memory picture on a rippling sheet (a Bezier patch) at <paramref name="center"/>, facing <paramref name="facing"/>
    /// (towards the viewer), turned by <paramref name="roll"/> degrees in its plane.
    /// </summary>
    private void Canvas(string name, Vector3 center, Vector3 facing, float w, float h, string tex, float alpha, float ripple, float phase, float roll, float glow = 1.1f)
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
        // the sheet in its own plane, rippling in two waves; the picture's top at +Y, its face towards -Z (the viewer)
        var sheet = Mesh(name + "Plachta", 5, 4, (i, j) =>
        {
            float u = i / 4f, v = j / 3f;
            float dz = ripple * (MathF.Sin(2.6f * t + 5 * u + phase) * 0.6f + MathF.Sin(1.7f * t + 4 * v + 2 * phase) * 0.4f);
            return new Vector3((u - 0.5f) * w, (v - 0.5f) * h, dz);
        }, grid: 12);
        turn.Add(Glow(sheet, C(1f, 1f, 1f), alpha, tex, glow));
        frame.Add(turn);
        scene.Add(frame);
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
        var rim = Glow(new DiskElement("VstupOkraj") { InnerRadius = 0, OuterRadius = 0.05f + 2.7f * open, SweepAngle = 360, QualityX = 40, QualityY = 3 },
            C(0.75f, 0.5f, 1f), 0.95f, "Portal.bmp", glow: 2.5f);
        var core = Glow(new DiskElement("VstupTma")
        {
            InnerRadius = 0, OuterRadius = 0.04f + 2.2f * open, SweepAngle = 360, QualityX = 40, QualityY = 3,
            RotationPermanent = true, RotationAngleZ = 360, RotationPeriod = 3,
        }, C(0.3f, 0.22f, 0.45f), 1f, "Tma.bmp");
        foreach (var (disk, back) in new[] { (rim, 0f), (core, 0.05f) })
        {
            Place(disk, toHim * back);
            PointZ(disk, toHim);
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
        // 4.5 .. 9.5 below and behind him: the dancer fills the sky
        if (Near(CutReveal, CutLook))
            Add("KamZjavenie", Kit.Lerp(hero + new Vector3(3, 3, -2), DancerChest + new Vector3(0, 6, 0), Smooth(4.8f, 8f, t)), 62, CutReveal, CutLook);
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

using System.Globalization;
using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The space-time tunnel behind the portal. It unfolds out of a dreamy pastel haze, the two fall into its mouth and
/// slide through it wildly: on the floor feet first, flipping over, head first up the walls, tumbling free, in a
/// corkscrew, while the tube undulates more and more, until its end throws them into a white light. The walls
/// are the 1998 paintings (<c>Paint001</c> to <c>Paint016</c>), whose white parts let a marbled pastel lining
/// behind them show through.
/// </summary>
internal sealed class Warp
{
    public const float Duration = 18f;

    // the shots (local time): outside, chase, first person, from ahead, chase, first person
    private const float CutInside = 3.5f, CutFirst = 7.5f, CutAhead = 10.5f, CutChase = 13.75f, CutLast = 16.5f;

    /// <summary>Where they fall into the tunnel's mouth.</summary>
    private const float Enter = 3.4f;

    public static IEnumerable<float> KeyTimes()
    {
        // a quarter of a second apart: the tunnel and the tumbling change fast; and one frame before the first
        // cut, which changes the fog
        for (int i = 0; i <= 72; i++)
        {
            float k = i * 0.25f;
            if (k == CutInside) yield return CutInside - 0.04f;
            yield return k;
        }
    }

    private static readonly Tunnel Tube = new()
    {
        Center = (s, t) =>
        {
            float a = 0.65f + 0.55f * Smooth(9, 15, t);           // it undulates harder and harder
            return new Vector3(s,
                a * (3.2f * MathF.Sin(0.1f * s - 0.8f * t) + 1.4f * MathF.Sin(0.23f * s + 0.5f * t + 1)),
                a * (3.6f * MathF.Sin(0.07f * s - 0.6f * t + 2) + 1.2f * MathF.Sin(0.29f * s - 1.1f * t)));
        },
        Radius = (s, t) => 2.5f * (1 + 0.16f * MathF.Sin(0.45f * s - 2f * t) + 0.07f * MathF.Sin(0.9f * s + 1.3f * t)),
        Segment = 2f,
    };

    private static readonly string[] Paintings = ["Paint001.bmp", "Paint002.bmp", "Paint006.bmp", "Paint016.bmp"];

    private static readonly Tunnel.Layer[] Walls =
    [
        // the paintings on the inside, turning slowly one way; the marbled lining behind them the other way
        new("TunelMalba", 1f, i => Paintings[(i + i / 6) % 4], i => Pastel(i / 6, 0.97f), SpinPerSecond: 16, Panels: 6),
        new("TunelSen", 1.25f, _ => "Snivy.bmp", i => Pastel(i + 2, 0.85f), SpinPerSecond: -24),
    ];

    private static Rgba Pastel(int i, float v) => (i % 4) switch
    {
        0 => C(v, 0.94f * v, v),
        1 => C(0.93f * v, v, v),
        2 => C(v, v, 0.9f * v),
        _ => C(v, 0.92f * v, 0.97f * v),
    };

    // ------------------------------------------------------------------ how far along they are

    /// <summary>Their speed along the tunnel: they fall in, gather speed, and at the end are drawn into the light.</summary>
    private static float Speed(float t) => 4 + 8 * Smooth(Enter, 9, t) + 6 * Smooth(16, 18, t);

    private static readonly float[] Along = BuildAlong();

    private static float[] BuildAlong()
    {
        var a = new float[(int)(Duration * 100) + 2];
        for (int i = 1; i < a.Length; i++)
        {
            float t = i / 100f;
            a[i] = t <= Enter ? 0 : a[i - 1] + Speed(t - 0.005f) / 100;
        }
        return a;
    }

    /// <summary>The astronaut's distance along the tunnel (0 at the mouth).</summary>
    public static float HeroS(float t)
    {
        float k = Math.Clamp(t, 0, Duration) * 100;
        int i = Math.Min((int)k, Along.Length - 2);
        return Kit.Lerp(Along[i], Along[i + 1], k - i);
    }

    /// <summary>Where the tunnel ends, in the light.</summary>
    private static readonly float ExitS = HeroS(Duration) + 6;

    private static float CreatureS(float t) => HeroS(t) + 2.4f + 0.6f * MathF.Sin(0.9f * t);

    /// <summary>Around the tube (degrees): 180 is its floor. Swinging up the walls, a corkscrew, then spinning.</summary>
    private static float Phi(float t) =>
        180 + 55 * MathF.Sin(1.1f * (t - Enter)) * Window(t, Enter, 4.2f, 13f, 13.75f)
            + 360 * Smooth(8f, 9.6f, t) + 640 * Smooth(13.6f, 18.2f, t);

    /// <summary>Head over heels (degrees): 180 is feet first on his back, a multiple of 360 head first on his belly.</summary>
    private static float Somersault(float t)
    {
        if (t < Enter) return 180 - 260 * (1 - t / Enter);
        return 180 + 180 * Smooth(5.2f, 6.2f, t) + 720 * Smooth(10.4f, 13.9f, t);
    }

    /// <summary>Off the wall towards the middle in the first-person shots, so that he looks down the tunnel and not at the wall.</summary>
    private static float Middle(float t) => 0.8f * Window(t, CutFirst - 0.4f, CutFirst, CutAhead, CutAhead + 0.4f) + 0.8f * Smooth(CutLast - 0.4f, CutLast, t);

    /// <summary>How free of the wall they are: 0 against it, 1 floating in the middle.</summary>
    private static float Free(float t) => Window(t, 10.2f, 10.9f, 13.3f, 14f);

    private readonly float t;
    private readonly Scene scene;
    private GroupElement head = null!, creature = null!;
    private Vector3 hero, critter;

    private Warp(float t, float offset)
    {
        this.t = t;
        scene = new Scene("Tunel" + (t + offset).ToString("0.0#", CultureInfo.InvariantCulture)) { AniTime = t + offset };
    }

    public static Scene Build(float t, float offset)
    {
        var w = new Warp(t, offset);
        w.Compose();
        return w.scene;
    }

    private bool Inside => t >= CutInside - 0.02f;

    private void Compose()
    {
        // the haze: far outside, close and lilac inside, and white towards the end
        scene.FogMode = FogMode.Linear;
        float end = Smooth(CutLast, Duration, t);
        var haze = Inside ? Mix(C(0.88f, 0.82f, 0.98f), C(1f, 0.97f, 0.93f), end) : C(0.86f, 0.8f, 0.95f);
        scene.FogColor = haze;
        scene.FogStart = Inside ? Kit.Lerp(8, 3, end) : 20;
        scene.FogEnd = Inside ? Kit.Lerp(44, 20, end) : 95;

        Pair();
        Wall();
        Lights();
        Source();
        Exit();
        Cameras();
        Backdrop(haze);
        var cam = scene.ActiveCamera!;
        // out of the white of the portal, and into the white at the end
        float veil = t < 1.2f ? 1 - Smooth(0, 0.8f, t) : t > 16.6f ? Smooth(17.1f, 17.9f, t) : -1;
        Riders.Veil(scene, cam, veil, C(1f, 0.98f, 0.96f));
    }

    private static Rgba Mix(Rgba a, Rgba b, float k) => C(Kit.Lerp(a.R, b.R, k), Kit.Lerp(a.G, b.G, k), Kit.Lerp(a.B, b.B, k), Kit.Lerp(a.A, b.A, k));

    // ================================================================== the tube

    private void Wall()
    {
        float s = HeroS(t);
        // outside, the whole unfolded part; inside, from a little behind the camera to beyond the haze
        float from = Inside ? s - 8 : 0, to = Inside ? s + 52 : 62;
        Tube.Build(scene, t, from, to, Walls, Open, sMax: ExitS);
    }

    /// <summary>The tunnel unfolds from its mouth, faster than they can fly.</summary>
    private float Open(float s) => Smooth(0.4f + s / 16, 1.0f + s / 16, t);

    private void Backdrop(Rgba haze)
    {
        // the clear colour is black; everything beyond the tube must be the dreamy haze
        var sky = Kit.Glow(new SphereElement("SnovePozadie") { Radius = 85, QualityX = 32, QualityY = 16, Alpha = -90 }, C(0.95f, 0.9f, 1f), tex: "Snivy.bmp");
        Place(sky, Transforms.World(scene.ActiveCamera!).Translation);
        scene.Insert(0, sky);
    }

    // ================================================================== the light they come from and go to

    private void Source()
    {
        // where the portal let them out: a white star that fades once they are in
        if (t > 5) return;
        var star = Kit.Glow(new SphereElement("Zdroj") { Radius = 0.7f, QualityX = 14, QualityY = 10 }, Mul(C(1f, 0.97f, 0.92f), 1 - Smooth(2.5f, 4.5f, t)), glow: 3);
        Place(star, Start);
        scene.Add(star);
        for (int k = 0; k < 6; k++)
        {
            var ray = Kit.Glow(new ConeElement($"ZdrojLuc{k}") { BaseRadius = 0.25f, TopRadius = 0.01f, Height = 2.6f + 0.8f * (k % 2), QualityX = 8, QualityY = 1 },
                C(1f, 0.97f, 0.9f), 0.45f * (1 - Smooth(2.5f, 4.5f, t)), glow: 2);
            Place(ray, Start);
            float a = k * 60 + 30 * t;
            PointZ(ray, new Vector3(0.3f, MathF.Sin(a * Deg), MathF.Cos(a * Deg)));
            scene.Add(ray);
        }
    }

    private static readonly Vector3 Start = new(-15, 4, -5);

    private void Exit()
    {
        if (t < CutChase) return;
        var f = Tube.At(ExitS, t);
        var light = Kit.Glow(new DiskElement("TunelVychod") { InnerRadius = 0, OuterRadius = Tube.Radius(ExitS, t) * 1.2f, SweepAngle = 360, QualityX = 30, QualityY = 2 },
            C(1f, 0.98f, 0.95f), glow: 4);
        Place(light, f.P);
        PointZ(light, -f.T);
        scene.Add(light);
    }

    // ================================================================== the two of them

    private void Pair()
    {
        float s = HeroS(t), phi = Phi(t), free = Free(t);
        Vector3 pos, up, front;
        if (t < Enter)
        {
            // flying in from the light, tumbling, towards the mouth
            var mouth = Tube.At(0, t);
            pos = Kit.Lerp(Start, mouth.P - mouth.T * 0.6f, MathF.Pow(t / Enter, 1.6f));
            up = mouth.T;
            front = Tube.Out(0, t, 180);
        }
        else
        {
            float r = Tube.Radius(s, t);
            // against the wall (lifted off it while he flips over), or floating in the middle
            float rho = Kit.Lerp(r - 0.45f - 0.6f * Window(t, 5f, 5.4f, 6f, 6.4f), 0.3f * r, MathF.Max(free, Middle(t)));
            pos = Tube.Point(s, t, phi, rho);
            up = Tube.At(s, t).T;
            front = Tube.Out(s, t, phi);
        }

        // the pose: loose and flailing, or head first with the arms ahead
        float flail = 0.45f * (1 - Smooth(3.2f, 3.8f, t)) + 0.25f * Window(t, Enter, 3.8f, 5f, 5.4f) + 0.8f * Window(t, 5f, 5.3f, 6f, 6.4f)
                      + Window(t, 10.3f, 10.8f, 13.5f, 13.9f);
        var p = Riders.Float(t, flail);
        Riders.Superman(p, Window(t, 6f, 6.6f, 10.3f, 10.8f) + Smooth(13.6f, 14.2f, t));
        // looking about in the first-person shot
        p.HeadYaw += 14 * MathF.Sin(1.3f * t) * Window(t, CutFirst - 0.5f, CutFirst, CutAhead, CutAhead + 0.5f);
        // and in first person straight along his body, down the tunnel
        p.HeadPitch -= 28 * MathF.Max(Window(t, CutFirst - 0.4f, CutFirst, CutAhead, CutAhead + 0.4f), Smooth(CutLast - 0.4f, CutLast, t));
        float roll = 90 * MathF.Sin(2.1f * (t - 10.5f)) * Window(t, 10.4f, 10.9f, 13.4f, 13.9f);
        head = Riders.Astronaut(scene, pos, up, front, Somersault(t), roll, p, t);
        hero = pos;

        // the creature a little ahead, tumbling like a ball all the way
        Vector3 cpos, cup, cfront;
        if (t < Enter)
        {
            cpos = pos + new Vector3(1.6f, 0.4f, 0.5f) * (1 - t / Enter) + Tube.At(0, t).T * 1.2f * (t / Enter);
            cup = Vector3.UnitY;
            cfront = Tube.At(0, t).T;
        }
        else
        {
            float sc = CreatureS(t), pc = phi + 35 + 20 * MathF.Sin(t);
            float r = Tube.Radius(sc, t);
            cpos = Tube.Point(sc, t, pc, Kit.Lerp(r - 0.6f, 0.35f * r, free));
            cup = -Tube.Out(sc, t, pc);
            cfront = Tube.At(sc, t).T;
        }
        creature = Riders.Creature(scene, cpos, cup, cfront, 220 * t, t, happy: 0.9f, glow: 0.5f, light: 0.6f);
        critter = cpos;
    }

    private void Lights()
    {
        // colours drifting through the spectrum, ahead of them and behind
        float s = HeroS(t);
        float h = t * 0.15f;
        scene.Add(Light("SvetloTunelA", Tube.At(Inside ? s + 3 : 2, t).P, Hue(h, 1.1f), ambient: C(0.18f, 0.16f, 0.22f), linear: 0.15f));
        scene.Add(Light("SvetloTunelB", Tube.At(Inside ? s - 2.5f : 0, t).P, Hue(h + 0.45f, 0.8f), linear: 0.2f));
    }

    private static Rgba Hue(float h, float v) =>
        C(v * (0.75f + 0.25f * MathF.Cos(6.2832f * h)), v * (0.75f + 0.25f * MathF.Cos(6.2832f * (h - 0.33f))), v * (0.75f + 0.25f * MathF.Cos(6.2832f * (h - 0.67f))));

    // ================================================================== cameras

    private void Cameras()
    {
        float s = HeroS(t), phi = Phi(t);
        var helmet = (CameraElement)head.FindChild("KamPrilba")!;
        CameraElement active = helmet;

        CameraElement Add(string name, Vector3 eye, Vector3 target, Vector3 up, float fov, float t0, float t1)
        {
            var cam = new CameraElement(name) { FieldOfView = fov };
            Place(cam, eye);
            AimRoll(cam, target, up);
            scene.Add(cam);
            if (t >= t0 && t < t1) active = cam;
            return cam;
        }

        // 0 .. 3.5 outside: the tube unfolds, they fall in from the light
        if (t <= CutInside + 0.5f)
            Add("KamRozvin", Kit.Lerp(new Vector3(-7, 3.5f, 13), new Vector3(-5, 2.5f, 11), Smooth(0, CutInside, t)),
                Kit.Lerp(new Vector3(-6, 2, -2), new Vector3(4, 0, -0.5f), Smooth(0.3f, 3.2f, t)), Vector3.UnitY, 55, 0, CutInside);
        // 3.5 .. 7.5 and 13.75 .. 16.5 chasing them, rolling with his wall at the bottom of the picture
        if (t >= CutInside - 0.5f && t <= CutFirst + 0.5f || t >= CutChase - 0.5f && t <= CutLast + 0.5f)
        {
            float sc = s - 3.6f;
            var eye = Tube.Point(sc, t, phi, 0.4f * Tube.Radius(sc, t));
            Add("KamTunel", eye, hero + Tube.At(s, t).T * 1.5f, -Tube.Out(s, t, phi), 64, CutInside, CutFirst);
            if (t >= CutChase && t < CutLast) active = (CameraElement)scene.FindChild("KamTunel")!;
        }
        // 7.5 .. 10.5 first person
        // 10.5 .. 13.75 from ahead: they come tumbling towards the camera
        if (t >= CutAhead - 0.5f && t <= CutChase + 0.5f)
        {
            float sc = s + 4.4f;
            var eye = Tube.Point(sc, t, 20 + 25 * MathF.Sin(0.8f * t), 0.3f * Tube.Radius(sc, t));
            Add("KamPred", eye, Kit.Lerp(hero, critter, 0.4f), Tube.At(sc, t).N, 60, CutAhead, CutChase);
        }
        // 16.5 .. 18 first person, into the light
        scene.SetActiveCamera(active);
    }
}

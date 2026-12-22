using System.Globalization;
using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The inner ride. The second tunnel is dark, lined with the pictures of his memories, and it drags him on, slowly
/// turning, limp. The memories fade one by one and the walls dissolve into the dark, until he drifts alone in an
/// unknown void, the helmet lamp the only light. The film ends there.
/// </summary>
internal sealed class Inner
{
    public const float Duration = 14f;

    private const float CutFirst = 4f, CutBack = 7.5f, CutVoid = 10f;

    public static IEnumerable<float> KeyTimes()
    {
        for (int i = 0; i <= 56; i++) yield return i * 0.25f;
    }

    private static readonly Tunnel Tube = new()
    {
        Center = (s, t) => new Vector3(s, 1.5f * MathF.Sin(0.08f * s - 0.5f * t), 1.8f * MathF.Sin(0.06f * s - 0.4f * t + 1)),
        Radius = (s, t) => 2.2f * (1 + 0.1f * MathF.Sin(0.4f * s - 1.2f * t)),
        Segment = 2.2f,
    };

    /// <summary>The memories on the walls fade with the distance along the tunnel; past this there are none.</summary>
    private const float WallsEnd = 56;

    private static float Fade(float s) => 1 - Smooth(26, WallsEnd - 4, s);

    /// <summary>The walls at <paramref name="t"/>: in the void they fade out and fall away from him.</summary>
    private static Tunnel.Layer[] Walls(float t)
    {
        float gone = 1 - Smooth(10, 12.5f, t);
        return
        [
            // smooth curved patches of one picture of the three memories, cross-fading into each other (see Warp.Walls);
            // an even number round, so that the checkerboard of patches closes
            new("VnutroSpomienky", 1f, _ => Pictures.MemoryAtlas, i => Mul(C(1f, 0.95f, 1f), 0.9f * Fade(i / 6 * 2.2f) * gone), SpinPerSecond: 9, Panels: 6,
                Smooth: true, Cell: i => (i + i / 6) % 3, AtlasGrid: Pictures.MemoryGrid, Overlap: 0.14f, OverlapAlong: false),
            new("VnutroTma", 1.25f, _ => "Tma.bmp", i => Mul(C(1f, 1f, 1f), (0.2f + 0.8f * Fade(i * 2.2f)) * gone), SpinPerSecond: -14),
        ];
    }

    /// <summary>His speed: dragged on, then slowing as the walls dissolve.</summary>
    private static float Speed(float t) => Kit.Lerp(5, 0.5f, Smooth(8.5f, 13.5f, t));

    private static readonly float[] Along = BuildAlong();

    private static float[] BuildAlong()
    {
        var a = new float[(int)(Duration * 100) + 2];
        a[0] = 2;
        for (int i = 1; i < a.Length; i++) a[i] = a[i - 1] + Speed((i - 0.5f) / 100) / 100;
        return a;
    }

    private static float HeroS(float t)
    {
        float k = Math.Clamp(t, 0, Duration) * 100;
        int i = Math.Min((int)k, Along.Length - 2);
        return Kit.Lerp(Along[i], Along[i + 1], k - i);
    }

    private readonly float t;
    private readonly Scene scene;
    private GroupElement head = null!;
    private Vector3 hero;

    private Inner(float t, float offset)
    {
        this.t = t;
        scene = new Scene("Vnutro" + (t + offset).ToString("0.0#", CultureInfo.InvariantCulture)) { AniTime = t + offset };
    }

    public static Scene Build(float t, float offset)
    {
        var w = new Inner(t, offset);
        w.Compose();
        return w.scene;
    }

    private void Compose()
    {
        // black fog: the tunnel ahead goes into the dark, and the clear colour is black too
        scene.FogMode = FogMode.Linear;
        scene.FogColor = C(0, 0, 0);
        scene.FogStart = 4;
        // in the void the fog thins again: nothing is left to hide, and he must stay in sight as the camera falls back
        scene.FogEnd = Kit.Lerp(Kit.Lerp(30, 16, Smooth(6, 10, t)), 60, Smooth(10, 11.5f, t));

        float s = HeroS(t);
        Pair(s);
        if (t < 12.6f)
            Tube.Build(scene, t, s - 8, s + 34, Walls(t), _ => 1 + 6 * Smooth(9.5f, 12.5f, t), sMax: WallsEnd, eye: Tube.At(s, t).P);
        // a soft violet light keeps him from black; the lamp lights the way
        scene.Add(Light("SvetloVnutro", Kit.Lerp(Tube.At(s + 2, t).P, hero + Tube.At(s, t).N * 2, Smooth(9, 11, t)), Mul(C(0.6f, 0.45f, 0.9f), 0.9f * (1 - 0.3f * Smooth(11, 14, t))), ambient: C(0.05f, 0.04f, 0.08f), linear: 0.3f));
        Cameras(s);
        var cam = scene.ActiveCamera!;
        Riders.Veil(scene, cam, t < 1.2f ? 1 - Smooth(0, 1f, t) : t > 12.6f ? Smooth(13f, 14f, t) : -1, C(0, 0, 0));
    }

    private float Phi => 180 + 38 * t;

    private void Pair(float s)
    {
        // limp, head first, turning slowly about himself as it drags him on
        var p = Riders.Float(t, 0);
        p.SwingL += 25 * Wave(t, 5f); p.SwingR += 25 * Wave(t, 5.5f, 0.3f);
        // in first person looking ahead along the tunnel; in the void, the lamp dims
        p.HeadPitch = -80 * Window(t, CutFirst - 0.4f, CutFirst, CutBack, CutBack + 0.4f) - 20;
        p.Lamp = 1 - 0.7f * Smooth(11, 14, t);
        float rho = 0.4f * (1 - Smooth(9, 12, t));
        hero = Tube.Point(s, t, Phi, rho);
        var f = Tube.At(s, t);
        head = Riders.Astronaut(scene, hero, f.T, Tube.Out(s, t, Phi), 25 * MathF.Sin(0.6f * t), 0, p, t);
    }

    private void Cameras(float s)
    {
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

        // 0 .. 4 behind him, the memories passing on the walls
        // 7.5 .. 10 the same, the walls fading
        if (t <= CutFirst + 0.5f || t >= CutBack - 0.5f && t <= CutVoid + 0.5f)
        {
            float sc = s - 3.2f;
            var cam = Add("KamTunel2", Tube.Point(sc, t, Phi + 160, 0.35f * Tube.Radius(sc, t)), hero + Tube.At(s, t).T * 1.2f, Tube.At(sc, t).N, 62, 0, CutFirst);
            if (t >= CutBack && t < CutVoid) active = cam;
        }
        // 4 .. 7.5 first person
        // 10 .. 14 the void: the camera falls back from him, and he dwindles in the dark
        if (t >= CutVoid - 0.5f)
        {
            float back = 3 + 6 * Smooth(CutVoid, Duration, t);
            var f = Tube.At(s, t);
            Add("KamPrazdno", hero - f.T * back + f.N * (0.8f + 0.25f * back), hero, f.N, 50, CutVoid, 99);
        }
        scene.SetActiveCamera(active);
    }
}

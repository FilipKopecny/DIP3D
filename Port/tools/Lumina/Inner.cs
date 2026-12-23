using System.Globalization;
using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The inner ride. The second tunnel is dark, lined with the pictures of his memories, and it drags him on, slowly
/// turning, limp, round its bends. Towards its end the walls turn pink and red, as if in a birth canal, then dissolve
/// into the dark, until he drifts alone in an unknown void, the helmet lamp the only light. Then he is born (see <see cref="Birth"/>).
/// </summary>
internal sealed class Inner
{
    public const float Duration = 18f;

    private const float CutFirst = 4f, CutBack = 8f, CutVoid = 14f;

    /// <summary>The last seconds of the walls: they turn pink and red.</summary>
    private const float PinkFrom = 11f;

    public static IEnumerable<float> KeyTimes()
    {
        for (int i = 0; i <= (int)(Duration * 4); i++) yield return i * 0.25f;
    }

    private static readonly Tunnel Tube = new()
    {
        // winding: tight bends up and down and to the sides, so that it turns out of sight ahead of him
        Center = (s, t) => new Vector3(s, 3f * MathF.Sin(0.2f * s - 0.5f * t), 3.5f * MathF.Sin(0.16f * s - 0.4f * t + 1)),
        Radius = (s, t) => 2.2f * (1 + 0.1f * MathF.Sin(0.4f * s - 1.2f * t)),
        Segment = 2.2f,
    };

    /// <summary>The walls end here, far ahead of him when they fall away; they fade out before it.</summary>
    private const float WallsEnd = 110;

    private static float Fade(float s) => 1 - Smooth(WallsEnd - 20, WallsEnd - 4, s);

    /// <summary>Where the memories have given way to the mucosa of the birth canal. Over the <see cref="BlendSegments"/>
    /// before it they fade out, segment by segment (see <see cref="Tunnel.Layer.Opacity"/>), into the mucosa behind them.</summary>
    private const int CanalSegment = 28, BlendSegments = 16;

    private static float CanalS => CanalSegment * Tube.Segment;

    /// <summary>How pink the walls are at <paramref name="s"/> along the tunnel: the memories blush on the way to the canal.</summary>
    private static float PinkAt(float s) => Smooth(CanalS - BlendSegments * Tube.Segment, CanalS, s);

    /// <summary>How far the light and the dark ahead have turned red, at <paramref name="t"/>.</summary>
    private static float Pink(float t) => Smooth(PinkFrom, CutVoid, t);

    /// <summary>The walls at <paramref name="t"/>: in the void they fade out and fall away from him.</summary>
    private static Tunnel.Layer[] Walls(float t)
    {
        float gone = 1 - Smooth(CutVoid, CutVoid + 2.5f, t);
        const int Round = 6;
        float S(int id) => id / Round * Tube.Segment;
        // the memories blush pink and red on the way and fade, segment by segment, into the mucosa behind them; the
        // dark lining behind both glows the red of flesh
        float Memories(int id) => Kit.Clamp01((CanalSegment - id / Round) / (float)BlendSegments);
        return
        [
            // the canal: a tube of mucosa a little outside the memories, from where they begin to fade. Added first, so
            // it is behind them
            new("VnutroSliznica", 1.03f, _ => Pictures.MucosaWall, id => Mul(C(1f, 0.9f, 0.92f), 0.9f * Fade(S(id)) * gone), SpinPerSecond: 9, Panels: Round,
                Smooth: true, Opacity: id => id / Round >= CanalSegment - BlendSegments ? 1 : 0, Chunk: 1),
            // the memories flowing into each other in one picture, mirrored from patch to patch round the tunnel and
            // along it, so that it runs on without a seam
            new("VnutroSpomienky", 1f, _ => Pictures.MemoryWall,
                id => Mul(Mix(C(1f, 0.95f, 1f), C(1f, 0.45f, 0.5f), PinkAt(S(id))), 0.9f * gone), SpinPerSecond: 9, Panels: Round,
                Smooth: true, Opacity: Memories, Chunk: 1),
            new("VnutroTma", 1.25f, _ => "Tma.bmp", i => Mul(Mix(C(1f, 1f, 1f), C(3.5f, 0.7f, 0.85f), PinkAt(i * Tube.Segment)), Fade(i * Tube.Segment) * gone),
                SpinPerSecond: -14),
        ];
    }

    /// <summary>His speed: dragged on, then slowing as the walls dissolve.</summary>
    private static float Speed(float t) => Kit.Lerp(5, 0.5f, Smooth(CutVoid - 1.5f, CutVoid + 3.5f, t));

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

    /// <summary>
    /// Beyond the walls, the fog's colour: the clear colour is black, and fog does not reach it, so where the tunnel ends
    /// or is left out it showed as a hard black hole in the red walls as they fell away.
    /// </summary>
    private void Backdrop()
    {
        var sphere = Glow(new SphereElement("VnutroPozadie") { Radius = 85, QualityX = 24, QualityY = 16 }, scene.FogColor);
        Place(sphere, Transforms.World(scene.ActiveCamera!).Translation);
        scene.Insert(0, sphere);
    }

    private void Compose()
    {
        // black fog: the tunnel ahead goes into the dark, and the clear colour is black too
        scene.FogMode = FogMode.Linear;
        // at the end of the tunnel the dark ahead glows a deep red
        scene.FogColor = Mul(C(0.4f, 0.05f, 0.09f), Pink(t) * (1 - Smooth(CutVoid, CutVoid + 2, t)));
        scene.FogStart = 4;
        // in the void the fog thins again, once the walls are gone: nothing is left to hide, and he must stay in sight as
        // the camera falls back
        scene.FogEnd = Kit.Lerp(Kit.Lerp(30, 16, Smooth(CutVoid - 4, CutVoid, t)), 60, Smooth(CutVoid + 2.5f, CutVoid + 3.5f, t));

        float s = HeroS(t);
        Pair(s);
        if (t < CutVoid + 2.6f)
            Tube.Build(scene, t, s - 8, s + 34, Walls(t), _ => 1 + 6 * Smooth(CutVoid - 0.5f, CutVoid + 2.5f, t), sMax: WallsEnd, eye: Tube.At(s, t).P);
        // a soft violet light keeps him from black; the lamp lights the way
        var glow = Mix(C(0.6f, 0.45f, 0.9f), C(1f, 0.4f, 0.45f), Pink(t) * (1 - Smooth(CutVoid, CutVoid + 2, t)));
        scene.Add(Light("SvetloVnutro", Kit.Lerp(Tube.At(s + 2, t).P, hero + Tube.At(s, t).N * 2, Smooth(CutVoid - 1, CutVoid + 1, t)), Mul(glow, 0.9f * (1 - 0.3f * Smooth(CutVoid + 1, Duration, t))), ambient: C(0.05f, 0.04f, 0.08f), linear: 0.3f));
        Cameras(s);
        Backdrop();
        var cam = scene.ActiveCamera!;
        Riders.Veil(scene, cam, t < 1.2f ? 1 - Smooth(0, 1f, t) : t > Duration - 1.4f ? Smooth(Duration - 1, Duration, t) : -1, C(0, 0, 0));
    }

    private float Phi => 180 + 38 * t;

    private void Pair(float s)
    {
        // limp, head first, turning slowly about himself as it drags him on
        var p = Riders.Float(t, 0);
        p.SwingL += 25 * Wave(t, 5f); p.SwingR += 25 * Wave(t, 5.5f, 0.3f);
        // in first person looking ahead along the tunnel; in the void, the lamp dims
        p.HeadPitch = -80 * Window(t, CutFirst - 0.4f, CutFirst, CutBack, CutBack + 0.4f) - 20;
        p.Lamp = 1 - 0.7f * Smooth(CutVoid + 1, Duration, t);
        float rho = 0.4f * (1 - Smooth(CutVoid - 1, CutVoid + 2, t));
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
        // 8 .. 14 the same, the walls turning pink and red
        if (t <= CutFirst + 0.5f || t >= CutBack - 0.5f && t <= CutVoid + 0.5f)
        {
            float sc = s - 3.2f;
            var cam = Add("KamTunel2", Tube.Point(sc, t, Phi + 160, 0.35f * Tube.Radius(sc, t)), hero + Tube.At(s, t).T * 1.2f, Tube.At(sc, t).N, 62, 0, CutFirst);
            if (t >= CutBack && t < CutVoid) active = cam;
        }
        // 4 .. 8 first person, looking down the tunnel at a point ahead on its centre line (his helmet would look
        // straight on, into the wall at the tight bends)
        if (t >= CutFirst - 0.5f && t <= CutBack + 0.5f)
        {
            var eye = Tube.Point(s + 0.6f, t, Phi, 0.3f);
            var ahead = Tube.At(s + 4.5f, t);
            Add("KamVpred", eye, ahead.P, Tube.At(s + 0.6f, t).N, 70, CutFirst, CutBack);
        }
        // 14 .. 18 the void: the camera falls back from him, and he dwindles in the dark
        if (t >= CutVoid - 0.5f)
        {
            float back = 3 + 6 * Smooth(CutVoid, Duration, t);
            var f = Tube.At(s, t);
            Add("KamPrazdno", hero - f.T * back + f.N * (0.8f + 0.25f * back), hero, f.N, 50, CutVoid, 99);
        }
        scene.SetActiveCamera(active);
    }
}

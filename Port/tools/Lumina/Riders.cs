using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The astronaut and the creature placed freely in space, beyond the portal: no ground and no water. Each one turns
/// about the middle of its body, so that a tumble or a somersault does not swing it around its feet.
/// </summary>
internal static class Riders
{
    /// <summary>Height of the middle of the astronaut's body above his feet.</summary>
    public const float AstroMiddle = 0.9f;

    /// <summary>
    /// Adds the astronaut with the middle of his body at <paramref name="pos"/>, his head towards <paramref name="up"/>
    /// and his front towards <paramref name="front"/>, then turned head over heels by <paramref name="somersault"/>
    /// degrees (about his own left-right axis) and rolled by <paramref name="roll"/> (about his own head-feet axis).
    /// Returns the head group (the helmet camera and lamp are in it).
    /// </summary>
    public static GroupElement Astronaut(GroupElement scene, Vector3 pos, Vector3 up, Vector3 front, float somersault, float roll, Story.Pose p, float t)
    {
        var rig = new GroupElement("AstroRigW");
        Place(rig, pos);
        var frame = new GroupElement("AstroOs");
        var (x, y, z) = Basis(up, front);
        Orient(frame, x, y, z, "astroOs");
        var tumble = new GroupElement("AstroKotrmelec") { Alpha = somersault, Beta = roll };
        var astro = new GroupElement("Astronaut") { Y = -AstroMiddle };
        var head = Story.AstronautBody(astro, p, t);
        tumble.Add(astro);
        frame.Add(tumble);
        rig.Add(frame);
        scene.Add(rig);
        return head;
    }

    /// <summary>
    /// Adds the creature with its middle at <paramref name="pos"/>, its feet away from <paramref name="up"/> and
    /// facing <paramref name="front"/>, tumbled by <paramref name="somersault"/> degrees. Returns its group.
    /// </summary>
    public static GroupElement Creature(GroupElement scene, Vector3 pos, Vector3 up, Vector3 front, float somersault, float t,
        float happy = 0.6f, float stalks = 0, float glow = 0.6f, float light = 0.5f)
    {
        var rig = new GroupElement("TvorRigW");
        Place(rig, pos);
        var frame = new GroupElement("TvorOs");
        var (x, y, z) = Basis(up, front);
        Orient(frame, x, y, z, "tvorOs");
        var creature = new GroupElement("Tvor") { Alpha = somersault, Y = -0.32f };
        Story.CreatureBody(creature, 1 + 0.07f * Wave(t, 1f, 0.25f), happy, Wave(t, 2f, 0.25f), stalks, glow);
        creature.Add(Light("SvetloTvor", new Vector3(0, 0.35f, 0), Mul(C(0.65f, 0.45f, 1f), light), linear: 0.6f, quadratic: 0.25f));
        frame.Add(creature);
        rig.Add(frame);
        scene.Add(rig);
        return creature;
    }

    /// <summary>The right-handed frame with Y along <paramref name="up"/> and Z as near <paramref name="front"/> as it can be.</summary>
    public static (Vector3 X, Vector3 Y, Vector3 Z) Basis(Vector3 up, Vector3 front)
    {
        var y = Vector3.Normalize(up);
        var z = Vector3.Normalize(front - y * Vector3.Dot(front, y));
        return (Vector3.Cross(y, z), y, z);
    }

    /// <summary>Floating, arms spread and drifting, legs loose: the pose of a body with nothing to stand on.</summary>
    public static Story.Pose Float(float t, float flail = 0, float lamp = 1)
    {
        var p = new Story.Pose { Lamp = lamp, LampPower = 1.6f, LampCutoff = 34, LampExponent = 16, LampLinear = 0.1f };
        p.SwingL = -20 + 12 * Wave(t, 3.1f) - 90 * flail * Wave(t, 0.9f, 0.1f);
        p.SwingR = -20 + 12 * Wave(t, 3.4f, 0.4f) - 90 * flail * Wave(t, 0.8f, 0.6f);
        p.AbdL = 45 + 15 * Wave(t, 2.7f) + 50 * flail * Wave(t, 0.7f, 0.3f);
        p.AbdR = -45 - 15 * Wave(t, 2.9f, 0.3f) - 50 * flail * Wave(t, 0.75f);
        p.BendL = p.BendR = -25;
        p.HipL = -12 + 10 * Wave(t, 2.3f) + 40 * flail * Wave(t, 0.85f, 0.2f);
        p.HipR = -8 + 10 * Wave(t, 2.6f, 0.5f) + 40 * flail * Wave(t, 0.95f, 0.7f);
        p.KneeL = 20 + 8 * Wave(t, 2.2f) + 30 * flail * MathF.Abs(Wave(t, 0.9f));
        p.KneeR = 16 + 8 * Wave(t, 2.5f, 0.3f) + 30 * flail * MathF.Abs(Wave(t, 1f, 0.4f));
        return p;
    }

    /// <summary>Head first with the arms stretched out ahead, like a diver (blended in by <paramref name="k"/>).</summary>
    public static void Superman(Story.Pose p, float k)
    {
        p.SwingL = Lerp(p.SwingL, -168, k);
        p.SwingR = Lerp(p.SwingR, -168, k);
        p.AbdL = Lerp(p.AbdL, 14, k);
        p.AbdR = Lerp(p.AbdR, -14, k);
        p.BendL = Lerp(p.BendL, -8, k);
        p.BendR = Lerp(p.BendR, -8, k);
        p.HipL = Lerp(p.HipL, 4, k);
        p.HipR = Lerp(p.HipR, 6, k);
        p.KneeL = Lerp(p.KneeL, 8, k);
        p.KneeR = Lerp(p.KneeR, 12, k);
        p.HeadPitch = Lerp(p.HeadPitch, -60, k);
    }

    /// <summary>Middle of the astronaut's body in world space.</summary>
    public static Vector3 Middle(GroupElement head) => Kit.World((GroupElement)head.Parent!.Parent!.Parent!, new Vector3(0, 0.44f, 0));

    /// <summary>The active camera's position and view direction (for culling).</summary>
    public static Culling.Shot Shot(Scene scene, float time, float fogEnd)
    {
        var cam = scene.ActiveCamera!;
        var w = Transforms.World(cam);
        return new Culling.Shot(time, w.Translation, Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitZ, w)), cam.FieldOfView,
            fogEnd, Moon: false, NewWorld: false, Subjects: []);
    }

    /// <summary>
    /// A glowing sphere round the camera, for a flash or a white-out: drawn last, it veils the whole picture by
    /// <paramref name="amount"/> (0 to 1). Below 0 there is none. Keep it, at 0, in the key states next to a flash,
    /// so that it fades rather than pops.
    /// </summary>
    public static void Veil(GroupElement scene, CameraElement cam, float amount, Rgba colour)
    {
        if (amount < 0) return;
        var veil = Kit.Glow(new SphereElement("Zavoj") { Radius = 0.3f, QualityX = 12, QualityY = 8 }, colour, Math.Clamp(amount, 0, 1));
        Place(veil, Transforms.World(cam).Translation);
        scene.Add(veil);
    }
}

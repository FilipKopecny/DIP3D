using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The two cosmic figures: the dancer in the ring of fire (after the Nataraja, Shiva as the lord of the dance) and
/// the creator as an old bearded man leaning out of the clouds (after the classic European picture). Both are built
/// at about human size in a group of their own, then scaled up some thirty times (<see cref="Kit.Scale"/>): their
/// limbs are cones between joints, which are computed for each key state, so the figures can move.
/// They are shadows made of the night sky: smoky, starry, a little see-through, with gold and light in places.
/// </summary>
internal static class Figures
{
    // ------------------------------------------------------------------ materials

    private static T Shade<T>(T e, float alpha = 0.9f) where T : Element => Kit.Glow(e, C(0.95f, 0.85f, 1f), alpha, "Tien.bmp");

    private static T Gold<T>(T e, float glow = 1.6f) where T : Element => Kit.Glow(e, C(1f, 0.78f, 0.32f), 1f, glow: glow);

    private static T Silver<T>(T e, float alpha = 0.92f) where T : Element => Kit.Glow(e, C(0.9f, 0.92f, 1f), alpha, "Brada.bmp", glow: 1.2f);

    /// <summary>A cone from <paramref name="a"/> to <paramref name="b"/> (its angles unwrapped, so it does not spin round between key states).</summary>
    public static ConeElement Limb(GroupElement g, string name, Vector3 a, Vector3 b, float r0, float r1, Func<ConeElement, ConeElement> mat, int sides = 12)
    {
        var d = b - a;
        var cone = new ConeElement(name) { BaseRadius = r0, TopRadius = r1, Height = MathF.Max(d.Length(), 1e-3f), QualityX = sides, QualityY = 1 };
        Place(cone, a);
        d = Vector3.Normalize(d);
        cone.Beta = MathF.Asin(Math.Clamp(d.X, -1, 1)) / Deg;
        cone.Alpha = Unwrap(name + ".pz", MathF.Atan2(-d.Y, d.Z) / Deg);
        g.Add(mat(cone));
        return cone;
    }

    private static SphereElement Ball(GroupElement g, string name, Vector3 p, float r, Func<SphereElement, SphereElement> mat, int q = 12)
    {
        var s = new SphereElement(name) { Radius = r, QualityX = q, QualityY = Math.Max(6, q * 2 / 3), Alpha = -90 };
        Place(s, p);
        g.Add(mat(s));
        return s;
    }

    /// <summary>Rotates <paramref name="p"/> about the point <paramref name="o"/>: <paramref name="yaw"/> about Y, then <paramref name="roll"/> about Z (degrees).</summary>
    private static Vector3 Turn(Vector3 p, Vector3 o, float yaw, float roll = 0) =>
        o + Vector3.Transform(p - o, Quaternion.CreateFromYawPitchRoll(yaw * Deg, 0, roll * Deg));

    // ================================================================== the dancer

    /// <summary>
    /// The cosmic dancer in <paramref name="g"/> (faces +Z, the standing foot at the origin, about 2.3 tall): four arms,
    /// the right foot on the dwarf of ignorance, the left leg raised and swung across, the front left arm pointing
    /// down to it (the refuge), the locks of hair flying, the drum and the flame in the upper hands, the ring of fire
    /// behind. <paramref name="t"/> drives the dance; <paramref name="eye"/> lights the third eye (0 to 1).
    /// </summary>
    public static void Dancer(GroupElement g, float t, float eye)
    {
        // the dance: a sway of the hips and the chest against each other, a beat of the raised leg, arms in a wave
        float beat = Wave(t, 3.2f), sway = Wave(t, 6.4f), lift = 0.5f + 0.5f * Wave(t, 3.2f, 0.25f);
        var pelvis = new Vector3(0.04f * sway, 1.0f - 0.03f * lift, 0);
        float lean = 8 * sway, twist = 10 * Wave(t, 6.4f, 0.15f);
        Vector3 Body(Vector3 p) => Turn(p, pelvis, twist, lean);

        // the standing right leg, bent, on the dwarf
        var hipR = pelvis + new Vector3(-0.12f, 0, 0);
        var kneeR = new Vector3(-0.34f, 0.55f - 0.03f * lift, 0.14f);
        var ankleR = new Vector3(-0.3f, 0.1f, 0.05f);
        Limb(g, "SivaStehnoP", hipR, kneeR, 0.11f, 0.078f, c => Shade(c));
        Limb(g, "SivaLytkoP", kneeR, ankleR, 0.078f, 0.05f, c => Shade(c));
        Limb(g, "SivaChodidloP", ankleR, ankleR + new Vector3(-0.04f, -0.05f, 0.14f), 0.04f, 0.03f, c => Shade(c));
        // the raised left leg, swung across to his right, foot hanging down
        var hipL = pelvis + new Vector3(0.12f, 0, 0);
        var kneeL = new Vector3(-0.08f + 0.04f * beat, 1.12f + 0.1f * lift, 0.42f);
        var ankleL = new Vector3(-0.48f + 0.04f * beat, 0.86f + 0.12f * lift, 0.34f);
        Limb(g, "SivaStehnoL", hipL, kneeL, 0.11f, 0.078f, c => Shade(c));
        Limb(g, "SivaLytkoL", kneeL, ankleL, 0.078f, 0.05f, c => Shade(c));
        Limb(g, "SivaChodidloL", ankleL, ankleL + new Vector3(-0.1f, -0.1f, 0.02f), 0.04f, 0.025f, c => Shade(c));
        Ball(g, "SivaKolenoL", kneeL, 0.065f, s => Shade(s), 8);
        Ball(g, "SivaKolenoP", kneeR, 0.065f, s => Shade(s), 8);
        // anklets
        Limb(g, "SivaNakotnikL", ankleL + new Vector3(0.012f, 0.02f, 0), ankleL - new Vector3(0.012f, 0.02f, 0), 0.05f, 0.05f, c => Gold(c), 10);
        Limb(g, "SivaNakotnikP", ankleR + new Vector3(0, 0.025f, 0), ankleR - new Vector3(0, 0.0f, 0), 0.05f, 0.05f, c => Gold(c), 10);

        // hips, waist, chest
        Limb(g, "SivaBoky", pelvis + new Vector3(0, -0.06f, 0), Body(pelvis + new Vector3(0, 0.16f, 0)), 0.16f, 0.11f, c => Shade(c), 14);
        var chest = Body(pelvis + new Vector3(0, 0.58f, 0));
        Limb(g, "SivaTrup", Body(pelvis + new Vector3(0, 0.14f, 0)), chest, 0.11f, 0.19f, c => Shade(c), 14);
        Limb(g, "SivaPas", Body(pelvis + new Vector3(0, 0.1f, 0)), Body(pelvis + new Vector3(0, 0.15f, 0)), 0.13f, 0.12f, c => Gold(c, 1.2f), 14);
        // the head, crown, eyes and third eye
        var neck = Body(pelvis + new Vector3(0, 0.66f, 0));
        var head = Body(pelvis + new Vector3(0.02f * sway, 0.82f, 0.02f));
        Limb(g, "SivaKrk", chest, neck, 0.06f, 0.05f, c => Shade(c), 10);
        Ball(g, "SivaHlava", head, 0.12f, s => Shade(s), 16);
        Limb(g, "SivaKoruna", head + new Vector3(0, 0.08f, -0.01f), head + new Vector3(0, 0.33f, -0.03f), 0.095f, 0.03f, c => Gold(c), 12);
        for (int side = -1; side <= 1; side += 2)
        {
            Ball(g, side < 0 ? "SivaOkoP" : "SivaOkoL", head + new Vector3(side * 0.045f, 0.015f, 0.105f), 0.016f, s => Kit.Glow(s, C(0.85f, 0.8f, 1f), 1, glow: 2), 8);
            Limb(g, side < 0 ? "SivaNausnicaP" : "SivaNausnicaL", head + new Vector3(side * 0.12f, -0.02f, 0), head + new Vector3(side * 0.125f, -0.1f, 0.01f), 0.025f, 0.012f, c => Gold(c), 8);
        }
        Ball(g, "SivaTretieOko", head + new Vector3(0, 0.06f, 0.115f), 0.018f + 0.012f * eye, s => Kit.Glow(s, C(1f, 0.55f + 0.4f * eye, 0.3f + 0.6f * eye), 1, glow: 1.5f + 3 * eye), 8);
        // the flying locks, a fan on each side, rippling in the dance
        for (int side = -1; side <= 1; side += 2)
        for (int k = 0; k < 5; k++)
        {
            string n = $"SivaVlas{(side < 0 ? "P" : "L")}{k}";
            var root = head + new Vector3(side * 0.08f, 0.04f - 0.02f * k, -0.04f);
            float spread = (k - 2) * 0.09f, ripple = 0.07f * Wave(t, 2.1f, 0.12f * k + (side < 0 ? 0 : 0.5f));
            var mid = root + new Vector3(side * 0.28f, spread * 0.6f + ripple, -0.05f);
            var tip = root + new Vector3(side * (0.6f + 0.05f * k), spread * 1.5f - ripple, -0.08f);
            Limb(g, n + "a", root, mid, 0.026f, 0.018f, c => Shade(c), 6);
            Limb(g, n + "b", mid, tip, 0.018f, 0.004f, c => Shade(c), 6);
            if (k % 2 == 0) Ball(g, n + "K", tip, 0.022f, s => Kit.Glow(s, C(1f, 0.85f, 0.95f), 1, glow: 2), 6);
        }

        // four arms: shoulders, then elbow and hand per arm
        var shR = Body(pelvis + new Vector3(-0.2f, 0.55f, 0));
        var shL = Body(pelvis + new Vector3(0.2f, 0.55f, 0));
        float wave = Wave(t, 3.2f, 0.4f);
        Arm(g, "SivaRukaPZ", shR, Body(new Vector3(-0.52f, 1.73f + 0.04f * wave, -0.1f)), Body(new Vector3(-0.57f, 2.08f + 0.05f * wave, -0.12f)));
        Arm(g, "SivaRukaLZ", shL, Body(new Vector3(0.52f, 1.73f - 0.04f * wave, -0.1f)), Body(new Vector3(0.6f, 2.05f - 0.05f * wave, -0.12f)));
        Arm(g, "SivaRukaPP", shR, Body(new Vector3(-0.44f, 1.36f, 0.12f)), Body(new Vector3(-0.42f, 1.66f + 0.03f * beat, 0.22f)));
        var elbowG = Body(new Vector3(0.33f, 1.42f, 0.2f));
        var wristG = new Vector3(-0.06f + 0.03f * beat, 1.3f + 0.03f * lift, 0.4f);
        Arm(g, "SivaRukaLP", shL, elbowG, wristG);
        // the pointing hand of the front left arm, drooping towards the raised foot
        var toFoot = Vector3.Normalize(ankleL - wristG);
        Limb(g, "SivaDlanLP", wristG, wristG + toFoot * 0.15f, 0.035f, 0.012f, c => Shade(c), 8);
        // the drum in the upper right hand, the flame in the upper left
        var drum = Body(new Vector3(-0.57f, 2.12f + 0.05f * wave, -0.12f));
        float shake = 25 * Wave(t, 0.8f);
        var axis = new Vector3(MathF.Cos(shake * Deg), MathF.Sin(shake * Deg), 0) * 0.07f;
        Limb(g, "SivaBubonA", drum - axis, drum, 0.05f, 0.008f, c => Gold(c, 1.3f), 10);
        Limb(g, "SivaBubonB", drum + axis, drum, 0.05f, 0.008f, c => Gold(c, 1.3f), 10);
        var flame = Body(new Vector3(0.6f, 2.1f - 0.05f * wave, -0.12f));
        Limb(g, "SivaOhen", flame, flame + new Vector3(0.02f * Wave(t, 0.7f), 0.2f, 0), 0.05f, 0.002f, c => Kit.Glow(c, C(1f, 0.6f, 0.2f), 0.95f, "Plamen.bmp", glow: 3), 10);
        // the raised palm of the front right arm (fear not)
        var palm = Body(new Vector3(-0.42f, 1.72f + 0.03f * beat, 0.23f));
        var hand = new RectangleElement("SivaDlanPP") { SizeX = 0.09f, SizeY = 0.11f };
        Place(hand, palm);
        g.Add(Shade(hand));

        // the dwarf under his foot, and the lotus
        Ball(g, "SivaTrpaslik", new Vector3(-0.3f, -0.05f, 0.06f), 0.11f, s => Kit.Glow(s, C(0.55f, 0.45f, 0.6f), 0.9f, "Tien.bmp"), 10);
        Ball(g, "SivaTrpaslikHlava", new Vector3(-0.47f, -0.03f, 0.1f), 0.06f, s => Kit.Glow(s, C(0.55f, 0.45f, 0.6f), 0.9f, "Tien.bmp"), 8);
        Limb(g, "SivaLotos", new Vector3(0, -0.24f, 0), new Vector3(0, -0.13f, 0), 0.62f, 0.45f, c => Gold(c, 1.2f), 20);

        // the ring of fire, turning slowly behind him
        var ring = Kit.Glow(new DiskElement("SivaKruh") { InnerRadius = 0, OuterRadius = 1.45f, SweepAngle = 360, QualityX = 48, QualityY = 3, Gamma = 9 * t },
            C(1f, 0.85f, 0.7f), 1f, "OhnivyKruh.bmp", glow: 2.5f);
        Place(ring, new Vector3(0, 1.05f, -0.25f));
        g.Add(ring);
    }

    private static void Arm(GroupElement g, string name, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
    {
        Limb(g, name + "A", shoulder, elbow, 0.07f, 0.055f, c => Shade(c), 10);
        Limb(g, name + "B", elbow, wrist, 0.055f, 0.038f, c => Shade(c), 10);
        Limb(g, name + "N", Kit.Lerp(elbow, wrist, 0.82f), Kit.Lerp(elbow, wrist, 0.9f), 0.04f, 0.04f, c => Gold(c), 8);
    }

    // ================================================================== the creator

    /// <summary>
    /// The creator in <paramref name="g"/>: an old man with a long beard, leaning out of the clouds, facing +Z (his
    /// chest at about y = 1.3). His right hand points at <paramref name="point"/> (a point in this group's frame) by
    /// <paramref name="reach"/> (0 to 1); his left is raised in blessing. <paramref name="eyes"/> opens his eyes.
    /// Returns the tip of his index finger.
    /// </summary>
    public static Vector3 Creator(GroupElement g, float t, Vector3 point, float reach, float eyes)
    {
        float breath = 0.015f * Wave(t, 5f), drift = Wave(t, 7f, 0.2f);
        // the robe, shoulders and head
        var chest = new Vector3(0, 1.3f + breath, 0.08f);
        Limb(g, "StvRucho", new Vector3(0, 0.3f, -0.05f), chest, 0.6f, 0.3f, c => Shade(c, 0.92f), 18);
        var head = new Vector3(0.02f * drift, 1.62f + breath, 0.14f);
        Limb(g, "StvKrk", chest, head, 0.11f, 0.09f, c => Shade(c), 10);
        Ball(g, "StvHlava", head, 0.17f, s => Shade(s, 0.95f), 18);
        // the face: a nose, the brows, the eyes opening as soft light
        Limb(g, "StvNos", head + new Vector3(0, 0.0f, 0.15f), head + new Vector3(0, -0.06f, 0.21f), 0.03f, 0.012f, c => Shade(c), 8);
        for (int side = -1; side <= 1; side += 2)
        {
            string n = side < 0 ? "P" : "L";
            Ball(g, "StvOko" + n, head + new Vector3(side * 0.06f, 0.035f, 0.145f), 0.006f + 0.012f * eyes, s => Kit.Glow(s, C(1f, 0.95f, 0.8f), 1, glow: 1 + 2.5f * eyes), 8);
            Limb(g, "StvObocie" + n, head + new Vector3(side * 0.02f, 0.085f, 0.155f), head + new Vector3(side * 0.12f, 0.075f + 0.01f * eyes, 0.12f), 0.018f, 0.008f, c => Silver(c), 6);
            Limb(g, "StvFuz" + n, head + new Vector3(side * 0.01f, -0.075f, 0.18f), head + new Vector3(side * 0.13f, -0.15f, 0.12f), 0.025f, 0.006f, c => Silver(c), 6);
        }
        // the hair flowing back and down, the beard down over the chest, moving in a cosmic wind
        for (int k = 0; k < 7; k++)
        {
            float a = (-70 + 140 * k / 6f) * Deg, w = 0.04f * Wave(t, 4f, 0.13f * k);
            var root = head + new Vector3(0.13f * MathF.Sin(a), 0.12f, -0.1f * MathF.Cos(a) - 0.02f);
            var tip = head + new Vector3(0.3f * MathF.Sin(a) + w, -0.25f - 0.08f * MathF.Abs(MathF.Sin(a)), -0.3f + w);
            Limb(g, $"StvVlasy{k}", root, tip, 0.07f, 0.02f, c => Silver(c, 0.9f), 8);
        }
        for (int k = 0; k < 7; k++)
        {
            float x = (k - 3) * 0.045f, w = 0.05f * Wave(t, 4.5f, 0.1f * k);
            var root = head + new Vector3(x, -0.1f - 0.03f * MathF.Abs(k - 3), 0.1f - 0.012f * MathF.Abs(k - 3));
            var mid = root + new Vector3(x * 0.4f + w * 0.5f, -0.3f, 0.08f);
            var tip = root + new Vector3(x * 0.2f + w, -0.62f + 0.06f * MathF.Abs(k - 3), 0.05f);
            Limb(g, $"StvBrada{k}a", root, mid, 0.065f, 0.05f, c => Silver(c), 8);
            Limb(g, $"StvBrada{k}b", mid, tip, 0.05f, 0.008f, c => Silver(c), 8);
        }
        // a faint halo
        var halo = Kit.Glow(new DiskElement("StvSvatoziara") { InnerRadius = 0.3f, OuterRadius = 0.36f, SweepAngle = 360, QualityX = 40, QualityY = 1 },
            C(1f, 0.9f, 0.6f), 0.6f, glow: 1.8f);
        Place(halo, head + new Vector3(0, 0.05f, -0.2f));
        g.Add(halo);

        // the right arm points; the left is raised in blessing
        var shR = chest + new Vector3(-0.3f, 0.02f, -0.02f);
        var shL = chest + new Vector3(0.3f, 0.02f, -0.02f);
        var rest = shR + new Vector3(-0.15f, -0.5f, 0.2f);
        var aim = Vector3.Normalize(point - shR);
        var hand = Kit.Lerp(rest, shR + aim * 0.82f, reach);
        var elbow = Kit.Lerp(shR, hand, 0.5f) + new Vector3(-0.08f, -0.14f, 0) * (1 - 0.5f * reach);
        Limb(g, "StvRukavP", shR, elbow, 0.11f, 0.09f, c => Shade(c, 0.92f), 12);
        Limb(g, "StvPredlaktieP", elbow, hand, 0.09f, 0.06f, c => Shade(c, 0.92f), 12);
        Ball(g, "StvDlanP", hand, 0.06f, s => Shade(s), 10);
        var dir = Vector3.Normalize(Kit.Lerp(Vector3.Normalize(hand - elbow), aim, reach));
        var fingertip = hand + dir * 0.2f;
        Limb(g, "StvPrstP", hand + dir * 0.03f, fingertip, 0.022f, 0.012f, c => Kit.Glow(c, C(1f, 0.95f, 0.85f), 1, glow: 1 + 2 * reach), 8);
        var elbowL = shL + new Vector3(0.22f, -0.2f, 0.18f);
        var handL = shL + new Vector3(0.28f, 0.22f + 0.02f * drift, 0.3f);
        Limb(g, "StvRukavL", shL, elbowL, 0.11f, 0.09f, c => Shade(c, 0.92f), 12);
        Limb(g, "StvPredlaktieL", elbowL, handL, 0.09f, 0.06f, c => Shade(c, 0.92f), 12);
        Ball(g, "StvDlanL", handL, 0.065f, s => Kit.Glow(s, C(1f, 0.92f, 0.75f), 0.95f, glow: 1.6f), 10);

        // the clouds he leans out of
        Rgba[] tints = [C(0.75f, 0.72f, 0.95f), C(0.95f, 0.75f, 0.9f), C(0.65f, 0.85f, 0.95f)];
        for (int k = 0; k < 7; k++)
        {
            float a = k * 51 * Deg;
            var c = new Vector3(0.55f * MathF.Cos(a), 0.25f + 0.12f * MathF.Sin(2 * a) + 0.02f * Wave(t, 6f, 0.1f * k), 0.45f * MathF.Sin(a) + 0.1f);
            Ball(g, $"StvOblak{k}", c, 0.32f + 0.1f * Rnd(k, 1201), s => Kit.Glow(s, tints[k % 3], 0.55f, "Snivy.bmp"), 14);
        }
        return fingertip;
    }
}

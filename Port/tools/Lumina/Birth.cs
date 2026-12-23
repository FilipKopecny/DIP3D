using System.Globalization;
using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// The birth, the film's end, through the newborn's eyes. Out of the dark of the canal a warm red light gathers: the
/// light through his closed eyelids. They open, heavily, onto a white, blurred glare: the operating lamp above him.
/// Two soft shapes lean in from the sides and his sight clears: a surgeon in a green cap and mask, his eyes smiling,
/// and a smiling midwife. Then something comes towards him from her side and his eye follows it, a moment late: a
/// pacifier in her hand, which comes right up to his eye and fills nearly all he sees. It stays there; then the dark.
/// <para>
/// The blur is his eye's, by real optics (<see cref="Delivery.Defocus"/>): what is not at the distance he focuses on
/// blurs by how far out of focus it is, times his pupil. So when he looks at the pacifier, the faces behind it blur
/// even more than her hand. All that is blurred is a picture (see <see cref="Delivery"/>): the renderers have no
/// depth of field.
/// </para>
/// </summary>
internal sealed class Birth
{
    public const float Duration = 20f;

    /// <summary>Film units per metre (the pictures are made in metres).</summary>
    public const float U = 10;

    /// <summary>The eyes open; his sight clears; the pacifier comes and stops; the end fades in.</summary>
    private const float Opening = 3.2f, ClearFrom = 4.6f, ClearTo = 11f, End = 18.5f;

    private const float KeyStep = Delivery.StepTime, PacifierFrom = Delivery.PacifierFrom, PacifierTo = Delivery.PacifierFrom + Delivery.PacifierWay;

    public static IEnumerable<float> KeyTimes()
    {
        for (int i = 0; i <= (int)(Duration / KeyStep); i++) yield return i * KeyStep;
    }

    private readonly float t;
    private readonly Scene scene;

    private Birth(float t, float offset)
    {
        this.t = t;
        scene = new Scene("Zrodenie" + (t + offset).ToString("0.0#", CultureInfo.InvariantCulture)) { AniTime = t + offset };
    }

    public static Scene Build(float t, float offset)
    {
        var w = new Birth(t, offset);
        w.Compose();
        return w.scene;
    }

    /// <summary>How clear his sight is: 0 a soft blur, 1 sharp.</summary>
    private float Clear => Smooth(ClearFrom, ClearTo, t);

    /// <summary>A newborn's first sight is blurred however he focuses: this much (sigma, radians), less as it clears.</summary>
    private float Sight => 0.07f * MathF.Pow(1 - Clear, 1.7f);

    /// <summary>
    /// The take of a picture <paramref name="size"/> pixels across, showing <paramref name="half"/> metres either side at
    /// <paramref name="distance"/>: his first blur and the blur of his focus together.
    /// </summary>
    private int Level(float distance, float half, int size, float scale = 1)
    {
        float defocus = Delivery.Defocus(t, distance), sigma = MathF.Sqrt(Sight * Sight + defocus * defocus);
        return Delivery.LevelFor(sigma * size * distance / (2 * half), size, scale);
    }

    /// <summary>How light it is: the dark of the canal, then the light through his eyelids, then the room.</summary>
    private float Light => Smooth(0.8f, 3.2f, t);

    /// <summary>
    /// How far his eyes are open: heavily at first, half, a little closed again, then wide; and one blink.
    /// </summary>
    private float Open
    {
        get
        {
            float o = 0.4f * Smooth(Opening, 4.1f, t) - 0.15f * Window(t, 4.1f, 4.5f, 4.6f, 5.1f) + 0.75f * Smooth(4.9f, 6.2f, t);
            // the blink: shut in the one key state at 7.25 s
            return MathF.Abs(t - 7.25f) < 0.01f ? 0 : Clamp01(o);
        }
    }

    private void Compose()
    {
        var cam = new CameraElement("KamNovorodenec") { FieldOfView = 60, Near = 0.05f, Far = 60 };
        // a newborn's head is never quite still
        var look = new Vector3(0.03f * Wave(t, 5.3f), 0.02f * Wave(t, 3.7f, 0.2f), -1);
        AimRoll(cam, look, new Vector3(0.05f * Wave(t, 6.1f, 0.4f), 1, 0));
        scene.Add(cam);
        scene.SetActiveCamera(cam);

        Room();
        Faces();
        Pacifier();
        Glare();
        Eyelids();
        // the dark of the canal at the start, and the dark at the end
        float dark = t < 1.2f ? 1 - Smooth(0.2f, 1.2f, t) : Smooth(End, Duration - 0.2f, t);
        Riders.Veil(scene, cam, t < 1.5f || t > End - 0.3f ? dark : -1, C(0, 0, 0));
    }

    /// <summary>A picture facing his eye at <paramref name="center"/> (metres), <paramref name="half"/> half its side (or its width).</summary>
    /// <remarks>A roll turns it about <paramref name="pivot"/> (the head), or about its middle.</remarks>
    private void Picture(string name, Vector3 center, float halfX, float halfY, string texture, Rgba colour, float alpha, float roll = 0, Vector3? pivot = null)
    {
        var picture = Glow(new RectangleElement(name) { SizeX = 2 * halfX * U, SizeY = 2 * halfY * U }, colour, alpha, texture);
        picture.TextureMorph = true;
        var (x, y, z) = Delivery.Axes(center);
        float c = MathF.Cos(roll * Deg), s = MathF.Sin(roll * Deg);
        var (rx, ry) = (x * c + y * s, y * c - x * s);
        var p = pivot ?? center;
        // the middle, turned about the pivot within the picture's plane
        var d = center - p;
        float dx = Vector3.Dot(d, x), dy = Vector3.Dot(d, y);
        Place(picture, (p + rx * dx + ry * dy + z * Vector3.Dot(d, z)) * U);
        Orient(picture, rx, ry, z, name);
        scene.Add(picture);
    }

    private void Room()
    {
        // the ceiling, a little larger than he sees of it; and the lamp's glare, wide while his sight is blurred
        float d = Delivery.RoomDistance, halfY = d * MathF.Tan(30 * Deg) * 1.25f, halfX = halfY * Delivery.RoomW / Delivery.RoomH;
        var center = new Vector3(0, 0, -d);
        Picture("ZrIzba", center, halfX, halfY, Delivery.Room(Level(d, halfX, Delivery.RoomW, Delivery.RoomBlur)), Gray(Light * (0.85f + 0.15f * (1 - Clear))), 1);
        var lampAt = new Vector3((Delivery.LampOnPicture.X - 0.5f) * 2 * halfX, (0.5f - Delivery.LampOnPicture.Y) * 2 * halfY, -d + 0.05f);
        var glare = Glow(new DiskElement("ZrLampaSvit") { InnerRadius = 0, OuterRadius = (0.55f + 0.9f * (1 - Clear)) * U, SweepAngle = 360, QualityX = 40, QualityY = 3 },
            C(1f, 0.97f, 0.9f), 0.85f * Light * (0.55f + 0.45f * (1 - Clear)), "Svit.png", glow: 2);
        Place(glare, lampAt * U);
        scene.Add(glare);
    }

    private void Faces()
    {
        // they lean in from the sides, the surgeon first; then they hardly move: a nod, a tilt of the head
        float surgeon = Smooth(4.4f, 8.2f, t), midwife = Smooth(5f, 8.8f, t);
        var sway = new Vector3(0.006f * Wave(t, 3.1f), 0.004f * Wave(t, 2.3f, 0.3f), 0);
        var s = Lerp(new Vector3(-0.56f, 0.13f, -0.76f), Delivery.SurgeonAt, surgeon) + sway
                + new Vector3(0, -0.012f * Window(t, 9.3f, 9.7f, 9.9f, 10.4f), 0);
        // once she lifts the pacifier she keeps still, so that her arm stays at her shoulder
        bool holding = t >= PacifierFrom - 0.01f;
        var m = Lerp(new Vector3(0.56f, 0.16f, -0.76f), Delivery.MidwifeAt, midwife) - sway * 0.8f * (1 - Smooth(PacifierFrom - 1, PacifierFrom - KeyStep, t));
        // the farther first; each picture is the head with its body going on below the frame
        var faces = new[]
        {
            ("ZrChirurg", s, Delivery.Surgeon(Level(s.Length(), Delivery.FaceHalf, Delivery.FaceSize)), -2 * surgeon + 2),
            ("ZrPorodna", m, (holding ? (Func<int, string>)Delivery.MidwifeHolding : Delivery.Midwife)(Level(m.Length(), Delivery.FaceHalf, Delivery.FaceSize)), 0f),
        }.OrderByDescending(f => f.Item2.Length());
        foreach (var (name, at, texture, roll) in faces)
            Picture(name, at + Delivery.BodyOffset, Delivery.BodyHalfX, Delivery.BodyHalfY, texture, Gray(0.97f), Light, roll, pivot: at);
    }

    private void Pacifier()
    {
        // her arm lifts it from below the frame: from the key state where her own hanging arm goes, it is in this
        // picture, so the two take over from each other unseen
        if (t < PacifierFrom - 0.01f) return;
        // a picture of each step of its way at every key state, his focus following it; then held, bobbing a little
        // in her hand
        int step = Math.Clamp((int)MathF.Round((t - PacifierFrom) / KeyStep), 0, Delivery.PacifierSteps - 1);
        var (center, half) = (Delivery.PacifierCenter, Delivery.PacifierHalf);
        var bob = new Vector3(0.0012f * Wave(t, 2.1f), 0.001f * Wave(t, 1.7f, 0.3f), 0.0012f * Wave(t, 2.9f, 0.6f)) * Smooth(PacifierTo, PacifierTo + 1, t);
        Picture("ZrCumel", center + bob, half * Delivery.PacifierW / Delivery.PacifierH, half, Delivery.Pacifier(step), Gray(0.97f), 1);
    }

    private void Glare()
    {
        // the first light dazzles him: a white haze over everything, which thins as his sight clears
        float haze = 0.72f * Smooth(Opening - 0.4f, Opening + 0.6f, t) * (1 - Smooth(ClearFrom, ClearTo - 0.5f, t));
        var veil = Glow(new RectangleElement("ZrOpar") { SizeX = 2.4f, SizeY = 1.4f }, C(1f, 0.98f, 0.95f), haze);
        Place(veil, new Vector3(0, 0, -1));
        scene.Add(veil);
    }

    private void Eyelids()
    {
        // close in front of his eye, the light shining through them red; they part, the upper one further
        float o = Open, glow = Light * (0.85f + 0.15f * Wave(t, 1.9f));
        var colour = Gray(0.8f * glow);
        // the lower lid a little further, so that the two never fight over the same depth where they overlap
        foreach (var (name, y, z, turn) in new[] { ("ZrViekoD", -0.092f - 0.45f * o, -0.51f, 180f), ("ZrViekoH", 0.09f + 0.5f * o, -0.5f, 0f) })
        {
            var lid = Glow(new RectangleElement(name) { SizeX = 1.4f, SizeY = 0.7f, Gamma = turn }, colour, 0.95f, Delivery.Eyelid);
            Place(lid, new Vector3(0, y, z));
            scene.Add(lid);
        }
    }
}

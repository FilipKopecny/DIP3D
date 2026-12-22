using System.Numerics;
using Overbryce.Core;
using Overbryce.Core.Model;
using static Lumina.Kit;

namespace Lumina;

/// <summary>
/// A tube through space that undulates: a centre line and a radius that change with the distance along it,
/// <c>s</c>, and with time. Its wall is a chain of short truncated cones, each pointed along the centre line and
/// overlapping the next a little so that no gap opens on the outside of a bend. There are two layers: an inner
/// one, painted (with see-through white, which shows the outer layer behind it), and an outer one.
/// </summary>
internal sealed class Tunnel
{
    /// <summary>The centre line at distance <c>s</c> (about the x coordinate) and time <c>t</c>.</summary>
    public required Func<float, float, Vector3> Center { get; init; }

    public required Func<float, float, float> Radius { get; init; }

    /// <summary>Length of one wall segment.</summary>
    public float Segment { get; init; } = 2f;

    /// <summary>Where the tunnel is at <paramref name="s"/>: the centre, the way along it, and its up and side (N, B).</summary>
    public (Vector3 P, Vector3 T, Vector3 N, Vector3 B) At(float s, float t)
    {
        var p = Center(s, t);
        var tan = Vector3.Normalize(Center(s + 0.05f, t) - Center(s - 0.05f, t));
        var b = Vector3.Normalize(Vector3.Cross(tan, Vector3.UnitY));
        var n = Vector3.Cross(b, tan);
        return (p, tan, n, b);
    }

    /// <summary>
    /// The direction from the axis to the wall at angle <paramref name="phi"/> (degrees): 0 is the tunnel's up,
    /// 180 its floor.
    /// </summary>
    public Vector3 Out(float s, float t, float phi)
    {
        var f = At(s, t);
        return MathF.Cos(phi * Deg) * f.N + MathF.Sin(phi * Deg) * f.B;
    }

    /// <summary>A point at <paramref name="rho"/> from the axis in direction <paramref name="phi"/>.</summary>
    public Vector3 Point(float s, float t, float phi, float rho) => Center(s, t) + rho * Out(s, t, phi);

    /// <summary>
    /// Wall layer: its name prefix, how far out (times the radius), its texture and colour per segment, and its spin.
    /// With <paramref name="Panels"/> above 0 the layer is a ring of that many flat tiles per segment instead of a
    /// cone, so that a picture keeps its proportions (a cone would stretch it once round the whole ring); the
    /// texture and colour functions then get <c>segment * Panels + tile</c>.
    /// </summary>
    internal sealed record Layer(string Name, float Scale, Func<int, string> Texture, Func<int, Rgba> Colour, float Alpha = 1, float SpinPerSecond = 0, float Glow = 1, int Panels = 0);

    /// <summary>
    /// Adds the wall segments that start between <paramref name="from"/> and <paramref name="to"/> (distances along
    /// the tunnel). <paramref name="open"/> gives each segment's opening, 0 to 1 (a segment still closed is left out).
    /// Returns the number of segments.
    /// </summary>
    public int Build(GroupElement scene, float t, float from, float to, IReadOnlyList<Layer> layers, Func<float, float>? open = null, float sMin = 0, float sMax = float.MaxValue)
    {
        int first = (int)MathF.Ceiling(MathF.Max(from, sMin) / Segment), last = (int)MathF.Floor(MathF.Min(to, sMax - Segment) / Segment);
        int count = 0;
        foreach (var layer in layers)
        for (int i = first; i <= last; i++)
        {
            float s0 = i * Segment, s1 = s0 + Segment;
            float k = open?.Invoke(s0) ?? 1;
            if (k <= 0.02f) continue;
            var p0 = Center(s0, t);
            var p1 = Center(s1, t);
            var d = p1 - p0;
            float len = d.Length();
            d /= len;
            if (layer.Panels > 0)
            {
                count += Tiles(scene, t, layer, i, s0 + Segment / 2, len, k);
                continue;
            }
            // a little longer than the segment, both ends, and alternately a hair wider, so overlaps do not flicker
            float over = 0.12f * len, wide = 1 + 0.006f * (i % 2);
            var cone = Kit.Glow(new ConeElement($"{layer.Name}{i}")
            {
                BaseRadius = Radius(s0, t) * layer.Scale * wide * k,
                TopRadius = Radius(s1, t) * layer.Scale * wide * k,
                Height = len + 2 * over,
                QualityX = 20, QualityY = 2,
            }, layer.Colour(i), layer.Alpha, layer.Texture(i), layer.Glow);
            Place(cone, p0 - d * over);
            PointZ(cone, d);
            cone.Gamma = layer.SpinPerSecond * t + 47 * i;
            scene.Add(cone);
            count++;
        }
        return count;
    }

    /// <summary>A ring of flat tiles round the tunnel at <paramref name="s"/>, facing its axis; each ring is turned a little against the last.</summary>
    private int Tiles(GroupElement scene, float t, Layer layer, int i, float s, float len, float open)
    {
        int n = layer.Panels;
        var f = At(s, t);
        float r = Radius(s, t) * layer.Scale * open, half = MathF.PI / n;
        for (int k = 0; k < n; k++)
        {
            float phi = layer.SpinPerSecond * t + 360f * k / n + 23 * i;
            var outward = MathF.Cos(phi * Deg) * f.N + MathF.Sin(phi * Deg) * f.B;
            int id = i * n + k;
            var tile = Kit.Glow(new RectangleElement($"{layer.Name}{i}_{k}") { SizeX = 2 * r * MathF.Sin(half) * 1.04f, SizeY = len * 1.06f },
                layer.Colour(id), layer.Alpha, layer.Texture(id), layer.Glow);
            Place(tile, f.P + outward * r * MathF.Cos(half));
            // the picture's top runs along the tunnel; its face looks at the axis
            Orient(tile, Vector3.Cross(f.T, -outward), f.T, -outward, tile.Name);
            scene.Add(tile);
        }
        return n;
    }
}

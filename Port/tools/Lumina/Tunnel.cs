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

    /// <summary>
    /// The tunnel's general direction. Its cones are turned in a frame where this is +Z: an element pointing along
    /// the world's X (a tunnel along X) is where its angles lock, and a small bend would flip them from one key state
    /// to the next, the cone swinging across the screen in between.
    /// </summary>
    public Vector3 Axis { get; init; } = Vector3.UnitX;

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
    /// <para>
    /// With <paramref name="Smooth"/> the layer is a smooth tube instead (a polygon mesh, new in 2.4), still in
    /// <paramref name="Panels"/> patches round each segment, each with its own picture: from the
    /// <paramref name="Cell"/> of an atlas (a grid of <paramref name="AtlasGrid"/> × <paramref name="AtlasGrid"/>
    /// pictures in the layer's texture), or, without one, the whole texture mirrored from patch to patch so that it
    /// runs on without a seam. With <paramref name="Overlap"/> the patches reach that far (a fraction of their size)
    /// into their neighbours, and alternate patches (a checkerboard) go into two meshes, the second a hair nearer the
    /// axis: a picture feathered at its borders then fades straight into the next one, with no gap between them.
    /// </para>
    /// <para>
    /// <paramref name="Opacity"/> per segment (for a smooth layer, per mesh, from its first segment) fades the layer out
    /// along the tunnel into a layer behind it; where it is 0 the layer is left out. A smooth layer's meshes hold
    /// <paramref name="Chunk"/> segments each (4 when 0): one segment each makes such a fade even.
    /// </para>
    internal sealed record Layer(string Name, float Scale, Func<int, string> Texture, Func<int, Rgba> Colour, float Alpha = 1, float SpinPerSecond = 0, float Glow = 1, int Panels = 0,
        bool Smooth = false, Func<int, int>? Cell = null, int AtlasGrid = 1, float Overlap = 0, float Lit = 0, bool OverlapAlong = true,
        Func<int, float>? Opacity = null, int Chunk = 0);

    private static float OpacityOf(Layer layer, int id) => layer.Opacity?.Invoke(id) ?? 1;

    /// <summary>
    /// A wall's material: it glows in the layer's colour, but the <see cref="Layer.Lit"/> share of it comes from the
    /// lights instead, so the walls shade with the tunnel's bends and darken away from the lights.
    /// </summary>
    private static T Wall<T>(T e, Layer layer, Rgba colour, string texture, float opacity = 1) where T : Element
    {
        Kit.Glow(e, colour, layer.Alpha * opacity, texture, layer.Glow);
        float lit = layer.Lit;
        if (lit <= 0) return e;
        e.Emission = new Rgba(colour.R * (1 - lit), colour.G * (1 - lit), colour.B * (1 - lit), 1);
        e.Diffuse = new Rgba(MathF.Min(1, colour.R * lit), MathF.Min(1, colour.G * lit), MathF.Min(1, colour.B * lit), layer.Alpha * opacity);
        e.Ambient = new Rgba(colour.R * lit * 0.3f, colour.G * lit * 0.3f, colour.B * lit * 0.3f, 1);
        return e;
    }

    /// <summary>
    /// Adds the wall segments that start between <paramref name="from"/> and <paramref name="to"/> (distances along
    /// the tunnel). <paramref name="open"/> gives each segment's opening, 0 to 1 (a segment still closed is left out).
    /// Returns the number of segments.
    /// </summary>
    public int Build(GroupElement scene, float t, float from, float to, IReadOnlyList<Layer> layers, Func<float, float>? open = null, float sMin = 0, float sMax = float.MaxValue,
        Vector3? eye = null)
    {
        int first = (int)MathF.Ceiling(MathF.Max(from, sMin) / Segment), last = (int)MathF.Floor(MathF.Min(to, sMax - Segment) / Segment);
        int count = 0;
        foreach (var layer in layers.Where(l => l.Smooth))
            count += Tube(scene, t, layer, first, last, open, sMin, sMax, eye);
        var (fx, fy, fz) = Kit.Frame(Axis, MathF.Abs(Vector3.Normalize(Axis).Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY);
        Vector3 Local(Vector3 v) => new(Vector3.Dot(v, fx), Vector3.Dot(v, fy), Vector3.Dot(v, fz));
        foreach (var layer in layers.Where(l => !l.Smooth))
        {
        GroupElement? cones = null;
        for (int i = first; i <= last; i++)
        {
            float s0 = i * Segment, s1 = s0 + Segment;
            float k = open?.Invoke(s0) ?? 1;
            if (k <= 0.02f || layer.Panels == 0 && OpacityOf(layer, i) <= 0) continue;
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
            }, layer.Colour(i), layer.Alpha * OpacityOf(layer, i), layer.Texture(i), layer.Glow);
            if (cones == null)
            {
                cones = new GroupElement(layer.Name + "Os");
                Orient(cones, fx, fy, fz, cones.Name);
            }
            // in the tunnel's own frame, its angles unwrapped, so that they never flip between key states
            var dl = Vector3.Normalize(Local(d));
            Place(cone, Local(p0 - d * over));
            cone.Beta = MathF.Asin(Math.Clamp(dl.X, -1, 1)) / Deg;
            cone.Alpha = Unwrap(cone.Name + ".a", MathF.Atan2(-dl.Y, dl.Z) / Deg);
            cone.Gamma = layer.SpinPerSecond * t + 47 * i;
            cones.Add(cone);
            count++;
        }
        if (cones != null) scene.Add(cones);
        }
        return count;
    }

    /// <summary>Segments in one tube mesh: a mesh keeps its vertices from key state to key state, so that it morphs.</summary>
    private const int DefaultChunk = 4;

    /// <summary>About the angle between the tube's vertices round it.</summary>
    private const float StepDegrees = 10f;

    /// <summary>Vertex rows along a patch, beyond the first.</summary>
    private const int AlongSteps = 2;

    /// <summary>
    /// The layer as a smooth tube: polygon meshes of <see cref="Layer.Chunk"/> segments each, every chunk that holds
    /// a segment from <paramref name="first"/> to <paramref name="last"/>, whole (a chunk keeps its vertex count, so it
    /// morphs from key state to key state). Its faces and normals look at the axis. Seen from <paramref name="eye"/>, the
    /// meshes are added from the farthest to the nearest: the see-through borders of a near one would otherwise hide
    /// the far one behind them in steps.
    /// </summary>
    private int Tube(GroupElement scene, float t, Layer layer, int first, int last, Func<float, float>? open, float sMin, float sMax, Vector3? eye)
    {
        var meshes = new List<(Element Mesh, int Chunk, Vector3 Middle)>();
        int minSeg = (int)MathF.Ceiling(sMin / Segment), maxSeg = (int)MathF.Floor((sMax - Segment) / Segment);
        if (sMax == float.MaxValue) maxSeg = int.MaxValue;
        int n = Math.Max(1, layer.Panels);
        float ov = layer.Overlap, ovs = layer.OverlapAlong ? ov : 0, span = 360f / n;
        int around = Math.Max(1, (int)MathF.Round(span * (1 + 2 * ov) / StepDegrees));
        bool checker = ov > 0;
        if (checker && n % 2 != 0) throw new ArgumentException("Overlapping patches need an even number round, so that the checkerboard closes.", nameof(layer));
        int count = 0;
        int chunk = layer.Chunk > 0 ? layer.Chunk : DefaultChunk;
        for (int c = FloorDiv(first, chunk); c <= FloorDiv(last, chunk); c++)
        {
            int s0 = Math.Max(c * chunk, minSeg), s1 = Math.Min(c * chunk + chunk - 1, maxSeg);
            float opacity = OpacityOf(layer, s0 * n);
            if (s1 < s0 || opacity <= 0) continue;
            for (int parity = 0; parity < (checker ? 2 : 1); parity++)
            {
                var pos = new List<float>();
                var nor = new List<float>();
                var uv = new List<float>();
                var idx = new List<int>();
                // the second half of the checkerboard a hair nearer the axis, so the overlaps do not flicker
                float inset = parity == 0 ? 1 : 0.994f;
                for (int i = s0; i <= s1; i++)
                {
                    // the rows of this segment's patches (reaching into the neighbours by the overlap): frames and radii
                    var rows = new (Vector3 P, Vector3 N, Vector3 B, float R)[AlongSteps + 1];
                    for (int j = 0; j <= AlongSteps; j++)
                    {
                        float s = (i - ovs + (1 + 2 * ovs) * j / AlongSteps) * Segment;
                        var f = At(s, t);
                        float k = Math.Max(open?.Invoke(s) ?? 1, 0.001f);
                        rows[j] = (f.P, f.N, f.B, Radius(s, t) * layer.Scale * k * inset);
                    }
                    for (int p = 0; p < n; p++)
                    {
                        if (checker && (i + p) % 2 != parity) continue;
                        int id = i * n + p;
                        int baseIndex = pos.Count / 3;
                        float phi0 = layer.SpinPerSecond * t + span * (p - ov);
                        for (int j = 0; j <= AlongSteps; j++)
                        for (int m = 0; m <= around; m++)
                        {
                            var row = rows[j];
                            float phi = (phi0 + span * (1 + 2 * ov) * m / around) * Deg;
                            var outward = MathF.Cos(phi) * row.N + MathF.Sin(phi) * row.B;
                            var v = row.P + outward * row.R;
                            pos.Add(v.X); pos.Add(v.Y); pos.Add(v.Z);
                            nor.Add(-outward.X); nor.Add(-outward.Y); nor.Add(-outward.Z);
                            // the picture's top runs along the tunnel; seen from the axis, its left-to-right runs against the angle
                            float a = 1 - (float)m / around, b = (float)j / AlongSteps;
                            if (layer.Cell != null)
                            {
                                int cell = layer.Cell(id), g = layer.AtlasGrid;
                                uv.Add((cell % g + a) / g);
                                uv.Add((g - 1 - cell / g + b) / g);
                            }
                            else
                            {
                                uv.Add(p % 2 == 0 ? a : 1 - a);
                                uv.Add(i % 2 == 0 ? b : 1 - b);
                            }
                        }
                        int w = around + 1;
                        for (int j = 0; j < AlongSteps; j++)
                        for (int m = 0; m < around; m++)
                        {
                            int q = baseIndex + j * w + m;
                            // counter-clockwise seen from the axis
                            idx.Add(q); idx.Add(q + w + 1); idx.Add(q + 1);
                            idx.Add(q); idx.Add(q + w); idx.Add(q + w + 1);
                        }
                    }
                }
                if (idx.Count == 0) continue;
                var data = new PolyMeshData(pos.ToArray(), nor.ToArray(), uv.ToArray(), idx.ToArray());
                string name = checker ? $"{layer.Name}{(parity == 0 ? "A" : "B")}{c}" : $"{layer.Name}{c}";
                var middle = Vector3.Zero;
                for (int q = 0; q < pos.Count; q += 3) middle += new Vector3(pos[q], pos[q + 1], pos[q + 2]);
                meshes.Add((Wall(new PolyMeshElement(name, data), layer, layer.Colour(s0 * n), layer.Texture(s0 * n), opacity), c, middle / (pos.Count / 3)));
                count++;
            }
        }
        // whole chunks, by the middle of their first half; the two halves of a chunk keep their order (the second,
        // nearer the axis, after the first), or the second would hide the first's borders
        if (eye is { } e)
        {
            var far = meshes.GroupBy(m => m.Chunk).ToDictionary(g => g.Key, g => Vector3.Distance(g.First().Middle, e));
            meshes = meshes.OrderByDescending(m => far[m.Chunk]).ToList();
        }
        foreach (var m in meshes) scene.Add(m.Mesh);
        return count;
    }
    private static int FloorDiv(int a, int b) => (int)MathF.Floor((float)a / b);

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
            if (OpacityOf(layer, id) <= 0) continue;
            var tile = Kit.Glow(new RectangleElement($"{layer.Name}{i}_{k}") { SizeX = 2 * r * MathF.Sin(half) * 1.04f, SizeY = len * 1.06f },
                layer.Colour(id), layer.Alpha * OpacityOf(layer, id), layer.Texture(id), layer.Glow);
            Place(tile, f.P + outward * r * MathF.Cos(half));
            // the picture's top runs along the tunnel; its face looks at the axis
            Orient(tile, Vector3.Cross(f.T, -outward), f.T, -outward, tile.Name);
            scene.Add(tile);
        }
        return n;
    }
}

using System.IO.Compression;
using System.Text;
using Overbryce.Core.Model;

namespace Overbryce.Core.IO;

/// <summary>
/// Reader/writer of the original <c>.ani</c> text format: a single stream of whitespace separated
/// tokens, <c>Animacia name fps Scena ... Koniec_sceny ... KoniecAnimacie</c>.
/// Files were written on Slovak Windows, so the default encoding is Windows-1250.
/// <para>
/// New in 2.4: a <c>.ani</c> file may also be a ZIP archive that holds that text as its one entry (see
/// <see cref="Animation.Compressed"/>). It is told apart by its first bytes, so plain text files read as before.
/// </para>
/// </summary>
public static class AniFile
{
    static AniFile()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static Encoding LegacyEncoding => Encoding.GetEncoding(1250);

    /// <summary>The first bytes of a ZIP archive (a local file header).</summary>
    private static ReadOnlySpan<byte> ZipMagic => "PK\u0003\u0004"u8;

    /// <summary>
    /// The time stamp of the entry in a compressed file: fixed, so that the same animation always gives the same bytes
    /// (a regenerated sample changes in git only when its content does). 1980-01-01 is the earliest a ZIP can hold.
    /// </summary>
    private static readonly DateTimeOffset ZipEntryTime = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Reads an animation, with the vertices of its polygon meshes from the mesh file next to it.</summary>
    public static Animation Load(string path)
    {
        var (text, compressed) = ReadText(path);
        var animation = Parse(text);
        animation.Compressed = compressed;
        if (PolyMeshes(animation).Any(m => m.Data == null && m.MeshId != null))
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(path))!;
            var candidates = new List<string>();
            if (animation.MeshFile != null) candidates.Add(Path.Combine(dir, Path.GetFileName(animation.MeshFile)));
            candidates.Add(Path.ChangeExtension(Path.GetFullPath(path), MeshStore.Extension));
            if (candidates.FirstOrDefault(File.Exists) is { } meshFile)
                ResolveMeshes(animation, MeshStore.Read(meshFile));
        }
        return animation;
    }

    /// <summary>
    /// Writes an animation; the vertices of its polygon meshes go to <c>name.meshes</c> next to it (only when it has
    /// any, so other files are written exactly as before). With <see cref="Animation.Compressed"/> the text is written
    /// as the one entry of a ZIP archive.
    /// </summary>
    public static void Save(Animation animation, string path)
    {
        var meshes = PolyMeshes(animation).Select(m => m.Data).OfType<PolyMeshData>().ToList();
        if (meshes.Count > 0)
        {
            string meshFile = Path.GetFileNameWithoutExtension(path).Replace(' ', '_') + MeshStore.Extension;
            MeshStore.Write(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, meshFile), meshes);
            animation.MeshFile = meshFile;
        }
        string text = Serialize(animation);
        if (!animation.Compressed)
        {
            File.WriteAllText(path, text, LegacyEncoding);
            return;
        }

        // written next to the file first, so a failure does not destroy the one there
        string temp = path + ".tmp";
        using (var file = File.Create(temp))
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            var entry = zip.CreateEntry(Path.GetFileName(path), CompressionLevel.SmallestSize);
            entry.LastWriteTime = ZipEntryTime;
            using var stream = entry.Open();
            stream.Write(LegacyEncoding.GetBytes(text));
        }
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Whether the file at <paramref name="path"/> is a compressed animation (a ZIP archive).</summary>
    public static bool IsCompressed(string path)
    {
        using var file = File.OpenRead(path);
        Span<byte> head = stackalloc byte[4];
        return file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) == head.Length && head.SequenceEqual(ZipMagic);
    }

    /// <summary>
    /// The text of an animation file, plain or compressed. Of a ZIP archive it reads the entry named like the file,
    /// else the only <c>.ani</c> entry, else the only entry: one renamed or zipped by hand reads as well.
    /// </summary>
    private static (string Text, bool Compressed) ReadText(string path)
    {
        if (!IsCompressed(path)) return (File.ReadAllText(path, LegacyEncoding), false);
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var files = zip.Entries.Where(e => !e.FullName.EndsWith('/')).ToList();
            var ani = files.Where(e => e.Name.EndsWith(".ani", StringComparison.OrdinalIgnoreCase)).ToList();
            var entry = files.FirstOrDefault(e => string.Equals(e.Name, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase))
                        ?? (ani.Count == 1 ? ani[0] : null)
                        ?? (files.Count == 1 ? files[0] : null)
                        ?? throw new AniFormatException($"{Path.GetFileName(path)} is a ZIP archive, but not one animation: it holds {files.Count} files, {ani.Count} of them .ani.");
            using var reader = new StreamReader(entry.Open(), LegacyEncoding);
            return (reader.ReadToEnd(), true);
        }
        catch (InvalidDataException ex)
        {
            throw new AniFormatException($"{Path.GetFileName(path)} is a damaged ZIP archive: {ex.Message}");
        }
    }

    /// <summary>Every polygon mesh element of every key state.</summary>
    public static IEnumerable<PolyMeshElement> PolyMeshes(Animation animation) =>
        animation.Scenes.SelectMany(s => s.Descendants()).OfType<PolyMeshElement>();

    /// <summary>Gives the polygon meshes that refer to a mesh by id their data; returns the number still missing.</summary>
    public static int ResolveMeshes(Animation animation, IReadOnlyDictionary<string, PolyMeshData> meshes)
    {
        int missing = 0;
        foreach (var m in PolyMeshes(animation))
        {
            if (m.Data != null || m.MeshId == null) continue;
            if (meshes.TryGetValue(m.MeshId, out var data)) m.Data = data;
            else missing++;
        }
        return missing;
    }

    public static Animation Parse(string text)
    {
        var r = new AniTokenReader(text);
        string tag = r.Next();
        if (tag != AniTags.Animation)
            throw new AniFormatException($"Not an animation file (starts with '{tag}', expected '{AniTags.Animation}').");

        var animation = new Animation(r.Next()) { Fps = r.NextFloat() };
        while (true)
        {
            tag = r.Next();
            if (tag == AniTags.AnimationEnd) break;
            if (tag != AniTags.Scene)
                throw new AniFormatException($"Expected '{AniTags.Scene}' or '{AniTags.AnimationEnd}' but found '{tag}'.");
            var scene = new Scene();
            scene.ReadCommon(r);
            scene.ReadBody(r);
            animation.Scenes.Add(scene);
        }

        if (animation.Scenes.Count == 0)
            throw new AniFormatException("The animation contains no key state.");

        // Overbryce 2.1 settings follow the end tag, where older versions stop reading
        AniExtensions.Read(r, animation);
        return animation;
    }

    public static string Serialize(Animation animation)
    {
        var w = new AniTokenWriter();
        w.Write(AniTags.Animation);
        w.Write(animation.Name);
        w.Write(animation.Fps);
        foreach (var scene in animation.Scenes) scene.Write(w);
        w.Write(AniTags.AnimationEnd);
        return w + AniExtensions.Write(animation);
    }

    /// <summary>Reads child elements into <paramref name="group"/> until <paramref name="endTag"/>.</summary>
    internal static void ReadChildren(AniTokenReader r, GroupElement group, string endTag)
    {
        while (true)
        {
            string tag = r.Next();
            if (tag == endTag) return;
            Element element = CreateElement(tag)
                ?? throw new AniFormatException($"Unknown element type '{tag}' in '{group.Name}'.");
            element.ReadCommon(r);
            element.ReadBody(r);
            group.Add(element);
        }
    }

    private static Element? CreateElement(string tag) => tag switch
    {
        AniTags.Light => new LightElement(),
        AniTags.Sphere => new SphereElement(),
        AniTags.Camera => new CameraElement(),
        AniTags.Disk => new DiskElement(),
        AniTags.Cone => new ConeElement(),
        AniTags.Mesh => new MeshElement(),
        AniTags.Box => new BoxElement(),
        AniTags.Rectangle => new RectangleElement(),
        AniTags.Triangle => new TriangleElement(),
        AniTags.Torus => new TorusElement(),
        AniTags.Group => new GroupElement(),
        _ => null,
    };
}

using System.IO.Compression;
using Overbryce.Core.IO;

namespace Overbryce.Core.Tests;

/// <summary>An .ani file may be a ZIP archive of its text (new in 2.4); plain text files read and save as before.</summary>
public sealed class CompressedAniTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "overbryce-zip-" + Guid.NewGuid().ToString("N"));

    public CompressedAniTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static string Sample(string name) => Path.Combine(AniFileTests.ScenesDir(), name);

    [Theory]
    [InlineData("Gule.ani")]
    [InlineData("ha1.ani")]
    [InlineData("Meshe.ani")]
    public void Compressed_file_reads_back_the_same_animation(string file)
    {
        var a = AniFile.Load(Sample(file));
        Assert.False(a.Compressed);
        string text = AniFile.Serialize(a);

        string path = Path.Combine(_dir, file);
        a.Compressed = true;
        AniFile.Save(a, path);
        Assert.True(AniFile.IsCompressed(path));
        Assert.True(new FileInfo(path).Length < AniFile.LegacyEncoding.GetByteCount(text));

        var loaded = AniFile.Load(path);
        Assert.True(loaded.Compressed);
        Assert.Equal(text, AniFile.Serialize(loaded));
    }

    [Fact]
    public void Plain_file_stays_plain_text()
    {
        var a = AniFile.Load(Sample("Gule.ani"));
        string path = Path.Combine(_dir, "Gule.ani");
        AniFile.Save(a, path);
        Assert.False(AniFile.IsCompressed(path));
        Assert.Equal(AniFile.Serialize(a), File.ReadAllText(path, AniFile.LegacyEncoding));
        Assert.False(AniFile.Load(path).Compressed);
    }

    [Fact]
    public void Compressed_file_is_the_same_bytes_every_time()
    {
        var a = AniFile.Load(Sample("Gule.ani"));
        a.Compressed = true;
        string path = Path.Combine(_dir, "Gule.ani");
        AniFile.Save(a, path);
        byte[] first = File.ReadAllBytes(path);
        Thread.Sleep(2100); // past the 2 s resolution of a ZIP time stamp
        AniFile.Save(a, path);
        Assert.Equal(first, File.ReadAllBytes(path));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Archive_zipped_by_hand_reads_whatever_its_entry_is_called()
    {
        string path = Path.Combine(_dir, "Renamed.ani");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            zip.CreateEntry("folder/", CompressionLevel.Optimal);
            zip.CreateEntryFromFile(Sample("Gule.ani"), "folder/Gule.ani");
        }
        var a = AniFile.Load(path);
        Assert.True(a.Compressed);
        Assert.Equal(AniFile.Serialize(AniFile.Load(Sample("Gule.ani"))), AniFile.Serialize(a));
    }

    [Fact]
    public void Archive_with_several_animations_is_refused()
    {
        string path = Path.Combine(_dir, "Two.ani");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(Sample("Gule.ani"), "Gule.ani");
            zip.CreateEntryFromFile(Sample("ha1.ani"), "ha1.ani");
        }
        Assert.Throws<AniFormatException>(() => AniFile.Load(path));
    }

    [Fact]
    public void Damaged_archive_is_a_format_error()
    {
        var a = AniFile.Load(Sample("Gule.ani"));
        a.Compressed = true;
        string path = Path.Combine(_dir, "Gule.ani");
        AniFile.Save(a, path);
        byte[] bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, bytes[..(bytes.Length / 2)]);
        Assert.Throws<AniFormatException>(() => AniFile.Load(path));
    }
}

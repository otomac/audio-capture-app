using AudioCaptureApp.Services;

namespace AudioCaptureApp.Tests;

/// <summary>
/// タイトルバーのバージョン（T216 / §17）。
/// </summary>
public class AppVersionInfoTests
{
    [Fact]
    public void FormatTitle_AppendsVersion()
    {
        Assert.Equal("音声キャプチャ 2026.09.28", AppVersionInfo.FormatTitle("2026.09.28"));
        Assert.Equal("音声キャプチャ 2026.09.28 (ci-123)", AppVersionInfo.FormatTitle(" 2026.09.28 (ci-123) "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FormatTitle_NoVersion_ReturnsAppTitleOnly(string? version)
    {
        Assert.Equal("音声キャプチャ", AppVersionInfo.FormatTitle(version));
    }

    [Fact]
    public void Version_IsEmbeddedFromVersionFile()
    {
        // ビルド時に VERSION を埋め込んでいる（REQ-VER-01）。印の有無はビルドの指定で変わるので、先頭だけを比べる。
        var expected = File.ReadAllText(FindVersionFile()).Trim();

        var version = AppVersionInfo.Version;

        Assert.NotNull(version);
        Assert.StartsWith(expected, version, StringComparison.Ordinal);
        // SDK が既定で付けるコミットのハッシュ（+abc123…）は付けない
        Assert.DoesNotContain('+', version);
    }

    [Fact]
    public void Read_AssemblyWithoutInformationalVersion_ReturnsNull()
    {
        // 動的に作ったアセンブリには属性が無い
        var assembly = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(
            new System.Reflection.AssemblyName("NoVersion"), System.Reflection.Emit.AssemblyBuilderAccess.Run);

        Assert.Null(AppVersionInfo.Read(assembly));
    }

    private static string FindVersionFile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "VERSION");
            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("VERSION がリポジトリの中に見つからない");
    }
}
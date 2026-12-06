using System.Reflection;

namespace AudioCaptureApp.Services;

/// <summary>
/// exe に埋め込んだバージョン（REQ-VER-01 / 02）と、それを付けたメインウィンドウのタイトル。
/// </summary>
/// <remarks>
/// バージョンはビルド時にリポジトリ直下の <c>VERSION</c> から <c>AssemblyInformationalVersion</c> へ入る
/// （<c>AudioCaptureApp.csproj</c>）。リリース以外のビルドでは <c>2026.09.28 (dev)</c> のように印が付いている。
/// </remarks>
public static class AppVersionInfo
{
    /// <summary>バージョンを付ける前のメインウィンドウのタイトル。</summary>
    public const string AppTitle = "音声キャプチャ";

    /// <summary>このアプリの exe に埋め込んだバージョン。取れなければ <c>null</c>。</summary>
    public static string? Version { get; } = Read(typeof(AppVersionInfo).Assembly);

    /// <summary>アセンブリの <see cref="AssemblyInformationalVersionAttribute"/> を読む。無い・空なら <c>null</c>。</summary>
    public static string? Read(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var value = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>「音声キャプチャ &lt;バージョン&gt;」を作る。バージョンが無ければ「音声キャプチャ」だけ。</summary>
    public static string FormatTitle(string? version) =>
        string.IsNullOrWhiteSpace(version) ? AppTitle : $"{AppTitle} {version.Trim()}";
}
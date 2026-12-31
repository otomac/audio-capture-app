using System.Windows;
using System.Windows.Media;
using AudioCaptureApp.Controls;

namespace AudioCaptureApp.Tests;

/// <summary>
/// ステータスメッセージの全文ツールチップ（REQ-STATUS-02 / T218）で、省略したかどうかの判定。
/// </summary>
/// <remarks>
/// 実際の書体で測る。ステータスバーのメッセージと同じ書体・大きさ（<c>Theme.xaml</c> の <c>Font.Ui</c> /
/// <c>Font.Label</c>）と描画モード（<c>Display</c>）を使う。
/// </remarks>
public class TrimmedTextToolTipTests
{
    private const double LabelFontSize = 11;

    private static readonly Typeface StatusTypeface = new(
        new FontFamily("Yu Gothic UI, Segoe UI, Meiryo UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    private static double Measure(string text)
        => TrimmedTextToolTip.MeasureTextWidth(text, StatusTypeface, LabelFontSize, TextFormattingMode.Display, 1.0);

    private static bool Exceeds(string text, double availableWidth)
        => TrimmedTextToolTip.ExceedsWidth(
            text, StatusTypeface, LabelFontSize, TextFormattingMode.Display, 1.0, availableWidth);

    [Fact]
    public void ExceedsWidth_LongMessageInNarrowArea_ReturnsTrue()
    {
        // 1 行のステータスバーでメッセージに残っていた幅（約 160px）。保存先のパスは収まらない
        Assert.True(Exceeds(@"文字起こし完了: C:\Users\user\Documents\録音\20261216_103000_定例会議.transcript.txt", 160));
    }

    [Fact]
    public void ExceedsWidth_ShortMessageInWideArea_ReturnsFalse()
    {
        // 2 行にしたあとの 1 行目の幅（約 440px）。短いメッセージにはツールチップを出さない
        Assert.False(Exceeds("録音中...", 440));
    }

    [Fact]
    public void ExceedsWidth_TextThatJustFits_ReturnsFalse()
    {
        const string text = "デバイス一覧を更新しました (マイク 2 / スピーカー 3)";
        double width = Measure(text);

        Assert.True(width > 0);
        Assert.False(Exceeds(text, width));      // 測った幅ちょうどなら収まっている
        Assert.True(Exceeds(text, width - 1));   // 1px 足りなければ省略される
    }

    [Fact]
    public void ExceedsWidth_EmptyText_ReturnsFalse()
    {
        // 起動直後などメッセージが空のとき
        Assert.False(Exceeds("", 0));
    }
}
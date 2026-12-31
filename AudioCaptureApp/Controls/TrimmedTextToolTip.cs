using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace AudioCaptureApp.Controls;

/// <summary>
/// 省略表示（<see cref="TextBlock.TextTrimming"/>）する <see cref="TextBlock"/> に付け、
/// 文字列が収まりきらなかったときだけ、マウスを載せると全文をツールチップで出す添付プロパティ（REQ-STATUS-02）。
/// </summary>
/// <remarks>
/// WPF の <see cref="TextBlock"/> には「省略したか」を返す公開 API が無い。そこでツールチップを開く直前に、
/// 同じ書体・大きさ・描画モードで文字列の幅を測り、実際の幅と比べる。収まっていれば開かせない。
/// ツールチップはこのプロパティが作って対象の <c>ToolTip</c> に入れる（全文は対象の <c>Text</c> にバインドする）ので、
/// XAML で別にツールチップを指定しないこと。
/// </remarks>
public static class TrimmedTextToolTip
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(TrimmedTextToolTip),
            new PropertyMetadata(false, OnIsEnabledChanged));

    /// <summary>
    /// 測った幅が実際の幅をこれより大きく超えたときだけ「省略した」とみなす。
    /// <see cref="FormattedText"/> と <see cref="TextBlock"/> の丸めの違いで、収まっている文字列を省略と誤るのを防ぐ。
    /// </summary>
    private const double Tolerance = 0.5;

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    /// <summary>
    /// <paramref name="text"/> を指定の書体で 1 行に描いたとき、<paramref name="availableWidth"/> に収まらないか。
    /// 空の文字列は常に収まる。
    /// </summary>
    internal static bool ExceedsWidth(
        string text, Typeface typeface, double fontSize, TextFormattingMode formattingMode, double pixelsPerDip, double availableWidth)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        return MeasureTextWidth(text, typeface, fontSize, formattingMode, pixelsPerDip) - availableWidth > Tolerance;
    }

    /// <summary><paramref name="text"/> を指定の書体で 1 行に描いたときの幅（末尾の空白を除く）。</summary>
    internal static double MeasureTextWidth(
        string text, Typeface typeface, double fontSize, TextFormattingMode formattingMode, double pixelsPerDip)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            Brushes.Black,
            null,
            formattingMode,
            pixelsPerDip);
        return formatted.Width;
    }

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock textBlock)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            textBlock.ToolTip = CreateToolTip(textBlock);
            // 長いパスを読み切れるよう、マウスを載せている間は消さない
            ToolTipService.SetShowDuration(textBlock, int.MaxValue);
            textBlock.ToolTipOpening += OnToolTipOpening;
        }
        else
        {
            textBlock.ToolTipOpening -= OnToolTipOpening;
            textBlock.ClearValue(FrameworkElement.ToolTipProperty);
            textBlock.ClearValue(ToolTipService.ShowDurationProperty);
        }
    }

    private static ToolTip CreateToolTip(TextBlock owner)
    {
        var fullText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        _ = fullText.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = owner });
        return new ToolTip { Content = fullText };
    }

    private static void OnToolTipOpening(object sender, ToolTipEventArgs e)
    {
        var textBlock = (TextBlock)sender;
        double availableWidth = textBlock.ActualWidth - textBlock.Padding.Left - textBlock.Padding.Right;
        var typeface = new Typeface(textBlock.FontFamily, textBlock.FontStyle, textBlock.FontWeight, textBlock.FontStretch);
        bool trimmed = ExceedsWidth(
            textBlock.Text,
            typeface,
            textBlock.FontSize,
            TextOptions.GetTextFormattingMode(textBlock),
            VisualTreeHelper.GetDpi(textBlock).PixelsPerDip,
            availableWidth);

        if (!trimmed)
        {
            e.Handled = true;   // 収まっているので出さない（同じ文言が 2 か所に出るだけになる）
            return;
        }

        // 対象と同じ幅で折り返す。長いパスでも画面の端まで伸ばさない
        if (textBlock.ToolTip is ToolTip { Content: TextBlock fullText })
        {
            fullText.MaxWidth = textBlock.ActualWidth;
        }
    }
}
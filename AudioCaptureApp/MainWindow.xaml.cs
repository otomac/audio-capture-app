using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using AudioCaptureApp.ViewModels;

namespace AudioCaptureApp;

public partial class MainWindow : Window, IDisposable
{
    private readonly MainViewModel _viewModel = new();
    private LiveTranscriptWindow? _liveTranscriptWindow;
    private bool _disposed;

    /// <summary>終了確認（REQ-REC-11 / REQ-TRX-FILE-14）の進み具合。</summary>
    private enum CloseStage
    {
        /// <summary>まだ確認していない。</summary>
        NotAsked,

        /// <summary>「はい」の後、停止・中止の完了を待っている。</summary>
        ShuttingDown,

        /// <summary>後始末が済み、自分で <c>Close()</c> を呼び直した。</summary>
        Confirmed
    }

    private CloseStage _closeStage;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        // 補助ウィンドウの生成は View 層の責務（ADR-0002）。ViewModel はイベントで要求だけを上げる。
        // 補助ウィンドウには、それぞれの ViewModel（MainViewModel が保持する子）を渡す（ADR-0008）。
        _viewModel.FileTranscriptionRequested += ShowFileTranscriptionOptions;
        _viewModel.LiveTranscriptRequested += ShowLiveTranscript;
        _viewModel.SettingsRequested += ShowSettings;
        _viewModel.RecordingMetadataRequested += ShowRecordingMetadata;
        _viewModel.StopConfirmationRequested += ConfirmStop;
        _viewModel.SilenceWarningRequested += ShowSilenceWarning;
        Closing += MainWindow_Closing;
        Closed += (_, _) =>
        {
            _isClosed = true;
            Dispose();
        };
    }

    /// <summary>閉じ終えたか。「待たずに終了」（REQ-TRX-FILE-14 ③）と中止の完了が前後しても二重に閉じないため。</summary>
    private bool _isClosed;

    /// <summary>
    /// 進行中の作業があれば確認してから閉じる（REQ-REC-11 / REQ-TRX-FILE-14）。
    /// </summary>
    /// <remarks>
    /// <c>Closing</c> は <c>await</c> できないため、いったん <see cref="CancelEventArgs.Cancel"/> で
    /// 閉じるのを取り消し、停止・中止が終わってから自分で <see cref="Window.Close"/> を呼び直す。
    /// 呼び直した <c>Close()</c> はこのハンドラーをもう一度通るので、
    /// <see cref="_closeStage"/> で素通しさせる。
    /// <para>
    /// async void はイベントハンドラーのみ許可（20-architecture-standards.md §3-4）。
    /// <see cref="MainViewModel.ShutdownAsync"/> は内部で全例外を握るため、ここまで例外は伝播しない。
    /// </para>
    /// </remarks>
    private async void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_closeStage == CloseStage.Confirmed)
        {
            return;
        }

        if (_closeStage == CloseStage.ShuttingDown)
        {
            // 後始末の最中に × を押し直された。二重に走らせず、閉じるのだけを止める。
            e.Cancel = true;
            // ファイル文字起こしの中止を待っているなら、待たずに終える道を出す（REQ-TRX-FILE-14 ③ / T212）
            if (MainViewModel.ForceCloseConfirmationMessage(_viewModel.IsTranscribingFile) is { } forceMessage
                && MessageBox.Show(this, forceMessage, "音声キャプチャ", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                    == MessageBoxResult.Yes
                && _closeStage == CloseStage.ShuttingDown)
            {
                _closeStage = CloseStage.Confirmed;
                // Closing の中では Close() を呼べないので、抜けてから閉じる。
                // その前に中止が終わって閉じ終えていることがあるので、閉じていなければ閉じる
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (!_isClosed)
                    {
                        Close();
                    }
                });
            }
            return;
        }

        var message = MainViewModel.CloseConfirmationMessage(
            _viewModel.IsRecording, _viewModel.IsStopping, _viewModel.IsTranscribingFile);
        if (message == null)
        {
            return;
        }

        e.Cancel = true;
        // REQ-REC-12: 確認ダイアログの背後で録音を自動開始させない
        _viewModel.IsModalDialogOpen = true;
        MessageBoxResult answer;
        try
        {
            answer = MessageBox.Show(
                this, message, "音声キャプチャ", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        }
        finally
        {
            _viewModel.IsModalDialogOpen = false;
        }
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        _closeStage = CloseStage.ShuttingDown;
        await _viewModel.ShutdownAsync();
        if (_isClosed)
        {
            // 待っている間に「待たずに終了」を選ばれ、既に閉じている（REQ-TRX-FILE-14 ③）
            return;
        }
        _closeStage = CloseStage.Confirmed;
        Close();
    }

    /// <summary>
    /// 停止する前に、残っている文字起こしを処理し切るかどうかを確認する（REQ-TRX-LIVE-11）。
    /// </summary>
    /// <returns>「はい」＝すべて処理してから停止する。「いいえ」＝残りを捨てて停止する。</returns>
    private bool ConfirmStop(string message)
    {
        _viewModel.IsModalDialogOpen = true;
        try
        {
            return MessageBox.Show(
                this, message, "音声キャプチャ", MessageBoxButton.YesNo, MessageBoxImage.Question)
                == MessageBoxResult.Yes;
        }
        finally
        {
            _viewModel.IsModalDialogOpen = false;
        }
    }

    /// <summary>
    /// 無音が続いたときの警告（REQ-REC-14）。録音は止めない。
    /// 要求はレベルメーターのタイマーの中から来るので、タイマーの処理を抜けてから出す
    /// （タイマーの中で入れ子のメッセージループを回さない）。
    /// 録音中は別のアプリが前面にあることが多いので、親であるこのウィンドウを手前に出してから出す（T218）。
    /// </summary>
    private void ShowSilenceWarning(string message)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _viewModel.IsModalDialogOpen = true;
            try
            {
                BringToFront();
                MessageBox.Show(this, message, "音声キャプチャ", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                _viewModel.IsModalDialogOpen = false;
            }
        });
    }

    /// <summary>
    /// このウィンドウを他のアプリのウィンドウより手前に出す。最前面に固定はしない（REQ-REC-14 / T218）。
    /// </summary>
    /// <remarks>
    /// <see cref="Window.Topmost"/> を下ろすと、最前面固定でないウィンドウの中でいちばん上に置かれる
    /// （Win32 の <c>SetWindowPos</c> の <c>HWND_NOTOPMOST</c>）。並び順の変更は、前面にないアプリにも許されている。
    /// 親を持つダイアログは親より手前に出るので、この後に出す <c>MessageBox</c> も他のアプリより手前になる。
    /// 入力先（アクティブ）は移さない — 会議のチャットに打ち込んでいる Enter でダイアログが閉じないよう、<c>MessageBox</c> に任せる。
    /// メインウィンドウは最大化できない（<c>ResizeMode="CanMinimize"</c>）ので、最小化からは <c>Normal</c> に戻せばよい。
    /// </remarks>
    private void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Topmost = true;
        Topmost = false;
    }

    /// <summary>
    /// 停止処理の「打ち切り」（REQ-TRX-LIVE-11）。滞留した文字起こしを捨てるため、確認してから ViewModel へ渡す。
    /// </summary>
    private void AbortStopButton_Click(object sender, RoutedEventArgs e)
    {
        var message = MainViewModel.AbortStopConfirmationMessage(_viewModel.TranscriptionPendingSeconds);
        _viewModel.IsModalDialogOpen = true;
        MessageBoxResult answer;
        try
        {
            answer = MessageBox.Show(this, message, "音声キャプチャ", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        }
        finally
        {
            _viewModel.IsModalDialogOpen = false;
        }
        if (answer == MessageBoxResult.Yes)
        {
            _viewModel.AbortStop();
        }
    }

    /// <summary>
    /// ファイル文字起こしのオプション指定ダイアログをモーダルで開く（REQ-TRX-FILE-09）。
    /// </summary>
    private void ShowFileTranscriptionOptions()
    {
        var dialog = new FileTranscriptionOptionsWindow(_viewModel.FileTranscription) { Owner = this };
        ShowModal(dialog);
    }

    /// <summary>
    /// モーダルで開き、開いている間は録音の自動開始（REQ-REC-12）を止める。
    /// フラグの立て下げは View の責務（View → ViewModel の向き。ADR-0002）。
    /// </summary>
    private bool? ShowModal(Window dialog)
    {
        _viewModel.IsModalDialogOpen = true;
        try
        {
            return dialog.ShowDialog();
        }
        finally
        {
            _viewModel.IsModalDialogOpen = false;
        }
    }

    /// <summary>
    /// 録音停止後のメタデータ入力ダイアログをモーダルで開き、結果を ViewModel へ返す（REQ-REC-13）。
    /// <c>ShowDialog</c> は同期なので、停止処理の続き（終了確認の <c>Close()</c> を含む）はこの戻りを待つ。
    /// </summary>
    private void ShowRecordingMetadata()
    {
        var dialog = new RecordingMetadataWindow(_viewModel.RecordingMetadata) { Owner = this };
        var accepted = ShowModal(dialog) == true;
        _viewModel.RecordingMetadata.Complete(accepted);
    }

    /// <summary>
    /// 設定ウィンドウをモーダルで開く（REQ-SETWIN-02）。
    /// 録音中・停止処理中・ファイル文字起こし中は <c>ShowSettingsCommand</c> 側が無効なので
    /// ここへは来ない（REQ-SETWIN-05）。
    /// </summary>
    private void ShowSettings()
    {
        var dialog = new SettingsWindow(_viewModel.Settings) { Owner = this };
        ShowModal(dialog);
    }

    /// <summary>
    /// 文字起こし表示ウィンドウを開く。同時に 1 つだけ持ち、既に開いていれば手前に出す
    /// （REQ-LIVEVIEW-06）。<c>Owner</c> の設定により、メインウィンドウを閉じると
    /// 一緒に閉じる（REQ-LIVEVIEW-05）。
    /// </summary>
    private void ShowLiveTranscript()
    {
        if (_liveTranscriptWindow == null)
        {
            _liveTranscriptWindow = new LiveTranscriptWindow(_viewModel.LiveTranscript) { Owner = this };
            _liveTranscriptWindow.Closed += (_, _) => _liveTranscriptWindow = null;
            _liveTranscriptWindow.Show();
        }

        _liveTranscriptWindow.Activate();
    }

    private static bool TryGetSingleDroppedFile(DragEventArgs e, out string filePath)
    {
        filePath = string.Empty;
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return false;
        }
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length != 1)
        {
            return false;
        }
        filePath = files[0];
        return true;
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        bool accept = TryGetSingleDroppedFile(e, out _) && _viewModel.CanAcceptFileDrop;
        e.Effects = accept ? DragDropEffects.Copy : DragDropEffects.None;
        DropOverlay.Visibility = accept ? Visibility.Visible : Visibility.Collapsed;
        e.Handled = true;
    }

    private void Window_DragLeave(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
        if (!TryGetSingleDroppedFile(e, out var filePath))
        {
            return;
        }
        e.Handled = true;
        // 処理はすぐには始まらない。オプション指定ダイアログの表示要求が上がるだけ（REQ-TRX-FILE-02）。
        // このハンドラーの中でモーダルダイアログを開くと、ドラッグ元（エクスプローラー）の DoDragDrop が
        // ダイアログを閉じるまで戻らず、エクスプローラーが固まる。ハンドラーを先に戻してから開く（T177）。
        Dispatcher.BeginInvoke(() => _viewModel.TranscribeDroppedFile(filePath));
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    // ウィンドウは Closed イベントから 1 度だけ破棄される。
    // アンマネージドリソースは持たないため disposing == false のときは何もしない。
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || _disposed)
        {
            return;
        }
        _disposed = true;
        _viewModel.Dispose();
    }
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : value;
}
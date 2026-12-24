# T218 — メッセージ欄を広げ、見切れたメッセージをツールチップで読めるようにする

> **状態:** 完了 — 2026-12-16
> **台帳:** [docs/tasks/backlog.md](./backlog.md)

## 1. 目的

メインウィンドウ下部（ステータスバー）のメッセージ欄が狭く、メッセージが見切れる。しかも全文を見る方法が無い
（利用者の依頼 2026-12-16）。メッセージ欄の配置を見直して幅を広げ、それでも収まらないメッセージは
マウスを載せると全文が読めるようにする。

**現状（`MainWindow.xaml`）:** ステータスバーは 1 行で、左から「メッセージ（＋文字起こしの遅れ）」
「話者識別の状態（幅 132 固定）」「設定…」「保存先を開く」を並べている。ウィンドウは幅 480・リサイズ不可
（T154 D2）なので、メッセージに残る幅は**約 160px（全角 14 文字ほど）**しかない
（`manual/image/main-screen.png` でも「Whisperランタイム: GPU (Vulkan)」でほぼ一杯）。
保存先のパス（「文字起こし完了: C:\…\xxx.transcript.txt」）やエラーの理由はほぼ必ず見切れ、
`TextTrimming="CharacterEllipsis"` で「…」になったきり、続きを見る手段が無い。

## 2. スコープ境界

**やること**
- ステータスバーを 2 行に分ける。1 行目をメッセージ専用にして幅いっぱいを割り当て、
  話者識別の状態・「設定…」・「保存先を開く」を 2 行目へ移す
- メッセージが省略されたときだけ、マウスを載せると全文をツールチップで出す
- 1 行目のぶんだけウィンドウの高さを足す

**やらないこと（重要）**
- **メッセージの文言・出し方（`StatusMessage` を誰がいつ書くか）は変えない。ViewModel は触らない**
- **メッセージの履歴（過去のメッセージの一覧・ログ欄）は作らない**
- **ウィンドウの幅とリサイズ不可は変えない**（T154 D2）
- **ほかの省略表示（デバイス名のコンボボックス・話者識別の状態）にはツールチップを付けない**
- **文字起こしの遅れの表示（REQ-REC-07）の文言・ツールチップは変えない**（置き場は従来どおりメッセージの右隣）
- **README の画面写真（`manual/image/main-screen.png`）の撮り直し** — Windows で起動しないと撮れないため、本タスクの作業環境ではできない（§11 の残り）

## 3. 決定事項

実装中に蒸し返さない。変更するときは本セクションを直してから。

| # | 決定 | 結論 |
|---|---|---|
| D1 | 配置 | **ステータスバーを 2 行にする。** 1 行目＝メッセージ（右端に文字起こしの遅れ）で幅いっぱい（約 440px、全角 40 文字ほど）。2 行目＝左に話者識別の状態、右端に「設定…」「保存先を開く」。状態表示は左・操作は右に分ける。**却下:** ①ウィンドウ幅を広げる — T154 D2 の 480 を覆し、広げてもパスは収まらない。②メッセージを折り返して複数行にする — 文言の長さで高さが変わる（NFR-09）。固定 2 行にしても長いパスは収まらず、結局全文を見る手段が要る。③ボタンをカードの中へ移す — 「設定…」の導線（REQ-SETWIN-02）を変えることになり、依頼の範囲を超える。④メッセージの履歴欄 — 依頼より大きい |
| D2 | 文字起こしの遅れの置き場 | **1 行目の右端（従来どおりメッセージの右隣）。** 2 行目の空き（話者識別とボタンの間）は約 145px で、「文字起こしが 119 秒遅れています」（約 175px）が入らない。遅れが出るのは録音中で、そのときのメッセージは短い（「録音中...」等）ので、並べても困らない |
| D3 | 全文の見せ方 | **省略されているときだけ、マウスを載せるとツールチップで全文を出す。** 収まっているときは出さない（同じ文言が 2 か所に出るだけ）。ツールチップは**メッセージ欄と同じ幅で折り返す**（長いパスでも画面の端まで伸ばさない）。**マウスを載せている間は消さない**（長いパスを読み切れるように。`ToolTipService.ShowDuration` を最大にする） |
| D4 | 省略の判定 | **ツールチップを開く直前（`ToolTipOpening`）に、文字列の幅を `FormattedText` で測り、`TextBlock` の実際の幅と比べる。** WPF の `TextBlock` には「省略したか」を返す公開 API が無いため。書体・大きさ・描画モード（`TextOptions.TextFormattingMode`）・DPI は対象の `TextBlock` から取る。丸めの違いを吸収するため、差が 0.5px 以下なら「収まっている」とみなす。収まっていればイベントを処理済みにして開かせない |
| D5 | 実装の置き場 | **`Controls/TrimmedTextToolTip.cs`（添付プロパティ `IsEnabled`）。** View 層の部品で、`TextBlock` に `controls:TrimmedTextToolTip.IsEnabled="True"` と書けば付く。ツールチップはこのプロパティが作る（全文は対象の `Text` にバインドする）。ViewModel には何も足さない。幅の計算は `internal static` に切り出してテストする |
| D6 | 1 行目の高さとウィンドウの高さ | **1 行目は高さ 20 固定（`Size.StatusMessageHeight`）、2 行目との間隔 2。ウィンドウの高さは 404 → 426（+22）。** 2 行目は従来の 1 行と同じ部品（`Button.Small` の `MinHeight` 22）なので高さは変わらない。高さを固定するのは、文言で高さが変わらないようにするため（NFR-09）と、ウィンドウの高さを寸法の和で決められるようにするため（T158 D5 と同じやり方） |

## 4. 仕様書への影響

- [x] `docs/spec/01_requirements.md` — §18「ステータスバー」を新設（REQ-STATUS-01 配置 / REQ-STATUS-02 全文のツールチップ）。NFR-09 の「可変長のテキストは省略する」に、ステータスメッセージは全文をツールチップで読めることを足す
- [x] `docs/spec/02_architecture.md` — View 層の図と一覧に `Controls/TrimmedTextToolTip`
- [x] `docs/spec/03_class_diagram.md` — `TrimmedTextToolTip` と `MainWindow` からの関係
- [ ] `docs/spec/04_sequence_diagram.md` — 影響なし（処理の順序は変わらない）

## 5. アーキテクチャへの影響

- ADR: 不要。追加するのは View 層（`Controls/`）の添付プロパティ 1 つで、ViewModel・Service には触れない。
  層・依存方向・スレッドモデルは変わらない（ツールチップの処理は UI スレッドのイベントの中だけ）。新しいパッケージは無い

## 6. 変更ファイル一覧

| ファイル | 変更内容 |
|---|---|
| `AudioCaptureApp/MainWindow.xaml` | ステータスバーを 2 行にする。メッセージに `controls:TrimmedTextToolTip.IsEnabled="True"`。`Height` 404 → 426 |
| `AudioCaptureApp/Styles/Theme.xaml` | `Size.StatusMessageHeight`（20）を足す |
| `AudioCaptureApp/Controls/TrimmedTextToolTip.cs` | 新規。添付プロパティ、ツールチップの生成、`ToolTipOpening` での省略判定、`ExceedsWidth` / `MeasureTextWidth` |
| `AudioCaptureApp.Tests/TrimmedTextToolTipTests.cs` | 新規（§8） |
| 仕様書 | §4 の 3 つ |

## 7. 実装手順

### グループ A — 仕様書
- [x] **A1** §4 の 3 章を更新する

### グループ B — 実装
- [x] **B1** `Controls/TrimmedTextToolTip.cs` を作る
- [x] **B2** `Theme.xaml` に `Size.StatusMessageHeight` を足す
- [x] **B3** `MainWindow.xaml` のステータスバーを 2 行にし、ウィンドウの高さを 426 にする
- [x] **B4** `TrimmedTextToolTipTests.cs` を作る

### グループ Z — 検証（必須・最後に置く）
- [x] **Z1** `dotnet build AudioCaptureApp.slnx -c Debug` — 警告 0 件
- [x] **Z2** `dotnet format AudioCaptureApp.slnx --verify-no-changes` — 差分なし
- [x] **Z3** `dotnet test AudioCaptureApp.slnx -c Debug` — 全件成功（Windows の CI で実行）
- [x] **Z4** 仕様書（§4）の更新反映を読み直す

## 8. テスト一覧

`AudioCaptureApp.Tests/TrimmedTextToolTipTests.cs`（`ExceedsWidth` を実際の書体で測って確かめる）:

- **`ExceedsWidth_LongMessageInNarrowArea_ReturnsTrue`** — 保存先のパスを含む長いメッセージは、旧来の幅（160）に収まらないと判定する
- **`ExceedsWidth_ShortMessageInWideArea_ReturnsFalse`** — 「録音中...」は新しい幅（440）に収まると判定する（ツールチップを出さない）
- **`ExceedsWidth_TextThatJustFits_ReturnsFalse`** — 測った幅ちょうどなら収まっている、1px 足りなければ省略と判定する（境界）
- **`ExceedsWidth_EmptyText_ReturnsFalse`** — 空のメッセージ（起動直後など）ではツールチップを出さない

> **テストで守れない範囲:** ステータスバーの実際の見た目（2 行の並び・426px で下端まで収まるか）と、
> マウスを載せたときにツールチップが本当に開くか・閉じるかは、WPF の描画と入力の結果であり単体テストでは
> 検証できない。`dotnet build` が XAML をコンパイルしてバインド先と添付プロパティの解決を確かめるところまでが
> 機械で守れる範囲で、見た目と操作は Windows の実機で確かめる（§11）。

## 9. 未解決の質問

なし（D1〜D6 は依頼の「配置を見直す」「収まらないものはマウスオーバーでバルーン表示」から既定案として決めた。
見た目を確かめたうえで変えたい点があれば、本セクションを直してからやり直す）。

## 10. 前提

- `Button.Small` の高さは `MinHeight` の 22 で決まっている（文字 11px ＋ 上下の余白 2 ＋ 枠では 22 に届かない）。
  2 行目の高さは従来の 1 行と同じになる。
- 現在の 404 は内容の高さちょうどである（T154 で `SizeToContent` の実測 374、T158 で +30）。

## 11. 残り（Windows の実機で行うこと）

- 起動して、ステータスバーが 2 行で下端まで収まっていること（426 で過不足が無いこと）を目で確かめる
- 長いメッセージ（ファイル文字起こしの完了など）でマウスを載せると全文が出て、短いメッセージでは出ないことを確かめる
- README の画面写真（`manual/image/main-screen.png`）を撮り直す

---

## 実行結果 (2026-12-16)

作業環境は Linux のクラウドコンテナ（Windows ではない）で、.NET SDK 10.0.116 を入れて G1 / G2 を実行した。
WPF のプロジェクトを Linux でビルドするため `EnableWindowsTargeting=true` を付けている（Windows では不要。
解析の設定は同じ `Directory.Build.props` / `.editorconfig`）。G3 は Linux では動かない（テストホストが
Windows にしか無い `Microsoft.WindowsDesktop.App` を要求する）ため、`build-desktop` ワークフローをこのブランチで
手動実行し（windows-latest、コミット `53ee92b`、実行 ID 49746295203）、そこで 3 つとも確かめた。

| ゲート | Linux（ローカル） | Windows（CI） |
|---|---|---|
| `dotnet build` | 警告 0 件 / エラー 0 件（`--no-incremental`） | 警告 0 件 / エラー 0 件（Release） |
| `dotnet format` | 差分なし（92 ファイル中 0） | 差分なし |
| `dotnet test` | 実行できない | **577 件成功 / 0 件失敗 / 0 件スキップ** |

- テスト件数は T216 の 573 件（T217 は `VERSION` だけの変更）から、本タスクで足した 4 件ぶん増えた。
- 計画からの逸脱: なし
- **機械で確認できていない点:** ステータスバーの見た目（2 行の並び・426px で下端まで過不足なく収まるか）と、
  マウスを載せたときのツールチップの出方は、§11 のとおり Windows の実機で確かめる必要がある。
  CI の発行物（Artifacts の `desktop-package`）で確かめられる。

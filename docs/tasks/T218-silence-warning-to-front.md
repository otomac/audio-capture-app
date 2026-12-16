# T218 — 無音の警告ダイアログを、出したときに最前面へ持ってくる

> **状態:** 進行中 — 2026-12-16
> **台帳:** [docs/tasks/backlog.md](./backlog.md)

## 1. 目的

無音の警告（REQ-REC-14 / T210）のダイアログが他のアプリの後ろに出て、気づかれない。
録音中は会議アプリなど別のアプリを前面にしていることが多いので、ダイアログを出したときに最前面へ持ってくる。
利用者の依頼 (2026-12-16)「固定でなくてよいが、表示したタイミングで最前面に持ってくるようにしてほしい」。

## 2. スコープ境界

**やること**
- 無音の警告ダイアログを出すとき、メインウィンドウ（ダイアログの親）を他のアプリより手前に出し、その上にダイアログを出す
- メインウィンドウが最小化されていれば元に戻す

**やらないこと（重要）**
- **最前面に固定しない**（出したときだけ手前に出す。他のアプリをクリックすれば通常どおり後ろへ回る）
- **他のダイアログ（終了確認・停止の確認・打ち切りの確認・メタデータ入力・設定）は変えない** — どれも利用者の操作から出るので、出す時点でアプリが前面にある
- **警告の条件・文言・回数（REQ-REC-14 / REQ-CFG-16）は変えない**
- **入力先（アクティブなウィンドウ）の扱いは変えない** — 今までどおり `MessageBox` に任せる
- **Win32 の P/Invoke・新しいパッケージは使わない**

## 3. 決定事項

| # | 決定 | 結論 |
|---|---|---|
| D1 | 手前に出す方法 | **ダイアログの親であるメインウィンドウの `Topmost` を立ててすぐ下ろし、その後で今までどおり `MessageBox.Show(this, …)` を呼ぶ。** `Topmost` を下ろすと「最前面固定でないウィンドウの中でいちばん上」に置かれる（Win32 の `SetWindowPos` の `HWND_NOTOPMOST`。WPF の `Topmost` はこれを呼ぶ）。親を持つダイアログは親より手前に出るので、ダイアログも他のアプリより手前になる。並び順の変更は、Windows が前面にないアプリに禁じている「入力先を奪う」とは別扱いなので、前面にないアプリからでも効く |
| D2 | 採らなかった方法 | ① `MessageBoxOptions.DefaultDesktopOnly` / `ServiceNotification` — 最前面に**固定**され、親を指定できない（WPF が例外を投げる）。② Win32 の `MB_TOPMOST` — WPF の `MessageBoxOptions` に無く、渡すと例外になる。P/Invoke で直接呼んでも固定になる。③ 警告専用のウィンドウを作る — 部品が増え、今回の目的には大きすぎる |
| D3 | 固定するか | **しない。** `Topmost` はすぐに下ろす（利用者の依頼「固定でなくてよい」）。出した後は普通のウィンドウとして扱われる |
| D4 | メインウィンドウが最小化されていたら | **元に戻す（`WindowState.Normal`）。** 警告はデバイスの選択とミュートの確認を求めており、どちらもメインウィンドウにある。メインウィンドウは `ResizeMode="CanMinimize"` で最大化できないので、元の状態は必ず `Normal` である |
| D5 | 入力先を移すか（`Activate`） | **呼ばない。** `MessageBox` は今までどおり自分で入力先を取りに行く（前面にないアプリからは Windows が止め、タスクバーのボタンを点滅させる）。こちらから強めると、会議のチャットに打ち込んでいる Enter でダイアログが閉じて読まれないおそれがあるため、今以上には強めない |
| D6 | どこに書くか | **`MainWindow.xaml.cs` の `ShowSilenceWarning` の中（View 層）。** ダイアログの表示は View の責務（ADR-0002 / ADR-0008）。手前に出す処理は `private` のメソッド `BringToFront` に分ける |

## 4. 仕様書への影響

- [x] `docs/spec/01_requirements.md` — REQ-REC-14 に「ダイアログは出したときに最前面へ持ってくる（固定しない）。最小化されていれば元に戻す」を足し、実装箇所に `MainWindow.ShowSilenceWarning` / `BringToFront` を書く
- [ ] `docs/spec/02_architecture.md` — 変更なし（層もスレッドも増えない）
- [ ] `docs/spec/03_class_diagram.md` — 変更なし（`MainWindow` の `private` メソッドで、図は `ShowSilenceWarning` などの表示用メソッドを載せていない）
- [ ] `docs/spec/04_sequence_diagram.md` — 変更なし（流れは T210 のまま）

## 5. アーキテクチャへの影響

- ADR: 不要。View のコードビハインドの中だけの変更で、層構成・依存方向・スレッドは変わらない。新しいパッケージも使わない

## 6. 変更ファイル一覧

| ファイル | 変更内容 |
|---|---|
| `docs/spec/01_requirements.md` | REQ-REC-14 に手前に出す動きを追記 |
| `AudioCaptureApp/MainWindow.xaml.cs` | `ShowSilenceWarning` で `MessageBox` の前に `BringToFront` を呼ぶ。`BringToFront` を新設 |
| `README.md` | 無音の警告の説明に「他のアプリの手前に出る」を足す |

## 7. 実装手順

### グループ A — 仕様
- [x] **A1** REQ-REC-14 を直す (`docs/spec/01_requirements.md`)

### グループ B — 実装
- [x] **B1** `BringToFront` を足し、`ShowSilenceWarning` から呼ぶ (`AudioCaptureApp/MainWindow.xaml.cs`)
- [x] **B2** README の説明を直す (`README.md`)

### グループ Z — 検証（必須・最後に置く）
- [x] **Z1** `dotnet build AudioCaptureApp.slnx -c Debug` — 警告 0 件
- [x] **Z2** `dotnet format AudioCaptureApp.slnx --verify-no-changes` — 差分なし
- [x] **Z3** `dotnet test AudioCaptureApp.slnx -c Debug` — 全件成功
- [x] **Z4** 仕様書（§4）の更新反映を読み直す
- [ ] **Z5** 実機の Windows で確かめる（下の §8 の手順）

## 8. テスト一覧

ユニットテストは足さない。変更は View のコードビハインドだけで、ウィンドウの並び順は `AudioCaptureApp.Tests` では作れない。

> **テストで守れない範囲:** ダイアログが他のアプリの手前に出ること全部。実機の Windows で次を確かめる。
> `settings.json` の `SilenceWarningSeconds` を 10 にして録音を始め、
> ① 別のアプリ（ブラウザーなど）を最大化して前面にしたまま待つ → ダイアログがそのアプリの手前に出る、
> ② メインウィンドウを最小化して待つ → メインウィンドウが元に戻り、ダイアログが手前に出る、
> ③ ダイアログを出したまま別のアプリをクリックする → ダイアログが後ろへ回る（固定されていない）、
> ④ OK で閉じても録音が続いている。

## 9. 未解決の質問

1. **最小化中はメインウィンドウごと元に戻してよいか** — 選択肢: 元に戻す / 最小化のままダイアログだけ出す。
   *既定案: 元に戻す（D4）。確認をお願いします。*

## 10. 前提

- `Topmost` を立てて下ろすと、前面にないアプリのウィンドウでも他のアプリより手前に出ること（Win32 の `SetWindowPos` の仕様。この環境では Windows で動かせないため**未検証**。§8 の手順で確かめる）
- 親を持つ `MessageBox` は親より手前に出ること（Win32 の所有ウィンドウの仕様）

---

## 実行結果 (2026-12-16)

この作業環境は Linux で、テストのホストが要る `Microsoft.WindowsDesktop.App` が無いため、G3 はローカルで動かせなかった。
G1 / G2 はローカル（`EnableWindowsTargeting=true` を付けて）で、G1〜G3 はブランチ `claude/keen-knuth-b8yleb` に対して
CI（`build-desktop`、windows-latest、Release 構成）を手動で走らせて確かめた。

- `dotnet build` : 警告 0 件 / エラー 0 件（ローカル Debug・CI Release とも）
- `dotnet format`: 差分なし（ローカル: 90 ファイル中 0 件を整形。CI も成功）
- `dotnet test`  : 573 件成功 / 0 件失敗 / 0 件スキップ（CI 実行番号 137。ローカルでは動かせない）
- 実機の Windows での確認（§8 の Z5）: **未実施**。CI 137 の成果物 `desktop-package`（`AudioCaptureApp-ci-137-win-x64.zip`）で確かめられる
- 計画からの逸脱: ゲートの G3 を CI に任せたため、G3 の結果を見る前にコミット・push した（CI はブランチの push では走らず、手動で走らせるにはコミットが要るため）

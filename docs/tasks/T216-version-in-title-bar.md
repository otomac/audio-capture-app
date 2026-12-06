# T216 — メインウィンドウのタイトルバーにバージョンを出す

> **状態:** 完了 — 2026-12-06
> **台帳:** [docs/tasks/backlog.md](./backlog.md)

## 1. 目的

起動しているアプリがどのバージョンか、画面から分かるようにする。今はアプリの中にバージョンを持っておらず、
メインウィンドウのタイトルは「音声キャプチャ」で固定だった。バージョンはリポジトリ直下の `VERSION`（[T189](./T189-version-file-in-release-zip.md)）にだけある。

## 2. 決定事項

| # | 決定 | 結論 |
|---|---|---|
| D1 | バージョンの出どころ | **`VERSION` をビルド時に exe へ埋め込む**（`InformationalVersion`）。リリースではタグとの一致を CI が確かめているので、タイトル・zip の名前（T207）・同梱の `VERSION` が同じ値になる。実行時にファイルを読む形にはしない（exe だけを取り出しても出るように） |
| D2 | リリース以外のビルド | **印を付ける**（利用者の選択）。CI は `(ci-<実行番号>)`、ローカルは `(dev)`、`release_*` タグの CI だけ付けない。`develop` の `VERSION` は直前のリリースの値なので、印が無いと見分けがつかない |
| D3 | 印の渡し方 | ビルドのプロパティ `AppBuildLabel`（既定 `dev`）。CI の「Decide build label」が発行に `release` / `ci-<実行番号>` を渡す。空の値を渡す形にしなかったのは、「指定なし（dev）」と「印なし」を取り違えないため |
| D4 | 表示 | 「音声キャプチャ 2026.09.28」。`MainViewModel.WindowTitle` にバインドする。補助ウィンドウのタイトルは変えない |
| D5 | コミットのハッシュ | SDK が既定で `InformationalVersion` の末尾に付ける `+<ハッシュ>` は付けない（`IncludeSourceRevisionInInformationalVersion=false`） |
| D6 | `VERSION` が無いとき | ビルドを失敗させる。付けないと SDK の既定の `1.0.0` がタイトルに出てしまう |

`InformationalVersion` は exe のプロパティの「製品バージョン」にも出る。`AssemblyVersion` / `FileVersion` は変えていない。

## 3. 仕様書への影響

- [x] `docs/spec/01_requirements.md` — §17 バージョン表示（REQ-VER-01 / 02、NFR-10 との関係）
- [x] `docs/spec/02_architecture.md` — 「配布」の行に、`VERSION` を exe に埋め込みタイトルに出すこと
- [x] `docs/spec/03_class_diagram.md` — `MainViewModel.WindowTitle` と `AppVersionInfo`
- [x] `docs/harness/70-build-configuration.md` — 配置図の `VERSION` の説明

## 4. アーキテクチャへの影響

- ADR: 不要。`AppVersionInfo` は状態を持たない静的クラスで Services に置いた（`RecordingMetadataFile` と同じ形）。ViewModel から呼ぶだけで、依存の向きは変わらない。新しいパッケージは無い

## 5. 変更ファイル一覧

| ファイル | 変更内容 |
|---|---|
| `AudioCaptureApp/AudioCaptureApp.csproj` | `VERSION` を読んで `InformationalVersion` にする。`AppBuildLabel`。`VERSION` が無ければ止める |
| `AudioCaptureApp/Services/AppVersionInfo.cs` | 新規。埋め込んだバージョンを読み、タイトルを作る |
| `AudioCaptureApp/ViewModels/MainViewModel.cs` | `WindowTitle` |
| `AudioCaptureApp/MainWindow.xaml` | `Title` を `WindowTitle` にバインド |
| `.github/workflows/build-desktop.yml` | 「Decide build label」を足し、発行に `AppBuildLabel` を渡す |
| `AudioCaptureApp.Tests/AppVersionInfoTests.cs` | 新規。6 件 |
| 仕様書・ハーネス | 上の 3 |

## 6. 確認

| ビルド | exe の製品バージョン | ウィンドウのタイトル |
|---|---|---|
| ローカルの `dotnet build`（Debug） | `2026.09.28 (dev)` | `音声キャプチャ 2026.09.28 (dev)` |
| CI と同じ発行・`AppBuildLabel=release`（単一ファイル） | `2026.09.28` | `音声キャプチャ 2026.09.28` |
| CI と同じ発行・`AppBuildLabel=ci-123` | `2026.09.28 (ci-123)` | — |

- タイトルは起動したプロセスの `MainWindowTitle` で読んだ。
- 「Decide build label」の判定を取り出し、`refs/tags/release_2026.09.28` → `release`、`refs/heads/develop` と `refs/pull/79/merge` → `ci-123` を確かめた。
- 検証の発行物は `C:\personal\dev\audio-capture-work\t216\`。

> **残り:** 実際の CI での表示は、この PR の CI の発行物（`ci-<実行番号>`）と次のリリース（印なし）で確かめる。

---

## 実行結果 (2026-12-06)

- `dotnet build` : 警告 0 件 / エラー 0 件
- `dotnet format`: 差分なし
- `dotnet test`  : 573 件成功 / 0 件失敗 / 0 件スキップ（追加 6 件）
- 計画からの逸脱: なし

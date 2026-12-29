# Developer Guide

## English

### Scope
This guide describes the current Praxis v2 Avalonia architecture. Test-specific operation is documented in [`TESTING_GUIDE.md`](TESTING_GUIDE.md).

### Tech Stack
- UI/App: Avalonia desktop (`Praxis.Avalonia`)
- Core logic and model state: .NET class library (`Praxis.Core`)
- Persistence: SQLite data layer (`Praxis.Data`)
- Tests: xUnit (`Praxis.Tests`)
- MVVM tooling: `CommunityToolkit.Mvvm`
- Versioning: `version.json` + Nerdbank.GitVersioning

### Architecture
- `Praxis.Core.Models.MainModel` owns command/search text, launcher buttons, recent buttons, and status state.
- `Praxis.Core.Models.LauncherButtonModel` owns per-button state and exposes only UI-independent values.
- `Praxis.Core.Services.ILauncherButtonRepository` keeps Core storage-neutral while allowing the Avalonia app to use SQLite for launcher buttons, Dock order, the selected theme, and launch logs.
- `Praxis.Core.Services.IStateSyncNotifier` keeps cross-window launcher-button change notifications behind a service contract. The Avalonia app currently uses `FileStateSyncNotifier`, which writes a small `buttons.sync` signal file in the app data directory.
- `Praxis.Data.Repositories.SqliteLauncherButtonRepository` owns database schema migration and launcher-button persistence.
- `Praxis.Avalonia.ViewModels.MainWindowViewModel` is intentionally thin. It exposes `MainModel`, commands that delegate to Model operations, and the state-sync subscription that asks the Model to reload external changes.
- `Praxis.Avalonia.Views.MainWindow` has no app-specific code-behind logic; it only loads XAML directly.
- Behaviors, converters, themes, and platform services may contain UI infrastructure logic.
- OS-specific command execution belongs behind service contracts such as `ILauncherExecutionService`.

### Project Layout
- `Praxis.Avalonia/Views/` - Avalonia windows and user-facing visual surfaces
- `Praxis.Avalonia/Behaviors/` - UI infrastructure behaviors such as frameless-window drag support
- `Praxis.Avalonia/Converters/` - UI-only value conversion from Core enum values to Avalonia types
- `Praxis.Avalonia/Themes/` - acrylic light/dark theme resources. On Windows the shell tints sit over the real acrylic backdrop, so the theme also clears the opaque background of Avalonia's `WindowDrawnDecorations`. On macOS the behavior requests `AcrylicBlur` ahead of the XAML's `Transparent` hint, and the shell uses translucent macOS tints. The behavior also clears the native window's background color and gives each native `NSVisualEffectView` an 8 px rounded `maskImage`, because behind-window blur ignores layer clipping. The system rounds and outlines the titled window, so on macOS the shell itself has no corner radius, outline, or highlight. Control colors and shadows are `Praxis*` tokens in the Light and Dark `ThemeDictionaries`; reference them with `DynamicResource`, and define every token in both dictionaries. Launcher-button, suggestion, and status fills come from `Converters/`
- `Praxis.Avalonia/Services/` - app-local desktop services such as command/default-app execution, macOS Dock icon setup, and file-backed state sync
- `Praxis.Core/Models/` - UI-independent state models and records
- `Praxis.Core/Logic/` - pure policy and resolver logic
- `Praxis.Core/Services/` - platform/service contracts
- `Praxis.Data/Entities/` - SQLite table entities compatible with v1 table names
- `Praxis.Data/Repositories/` - SQLite repository implementations
- `Praxis.Data/Storage/` - platform-aware app data path resolution

### Current Migration State
The Avalonia app loads launcher buttons from SQLite at startup, executes registered commands from the top command field, maintains command suggestions from loaded launcher records, writes newly created/edited/executed/moved/deleted launcher records back to SQLite, persists Dock order promoted from placement-area launcher-button clicks, writes launch logs, and uses a desktop execution service for direct commands or default-app opening. Command-field and Dock-button execution do not promote or reorder Dock entries. The former MAUI app project has been removed.

Launcher-button editing, drag/multi-select wiring, theme mode switching, and app-local cross-window launcher-button sync have been reintroduced. `MainModel` detects edit conflicts when a record was changed or deleted by another window, exposes Reload/Overwrite/Cancel state for the Avalonia conflict dialog, reloads immediately when no editor is open, and defers external reloads while the editor is open. `MainModel` saves the selected theme when it changes and reads it again on external reloads, so other open windows follow. `App` loads the saved theme before creating the main window, and is the only place that maps `SelectedTheme` to `RequestedThemeVariant`. Runtime error-log writes remain migration follow-up work and should be reintroduced behind shared service abstractions rather than view code.

The data layer keeps compatibility with existing `praxis.db3` files and also opens an existing `praxis.db` file in the same app data directory. Schema migration currently advances launcher databases to `PRAGMA user_version = 5`.

### macOS Window Notes
On macOS, Praxis v2 extends its content into the title bar and keeps the system's own close, minimize, and full-screen buttons (`WindowDecorations.Full` with `ExtendClientAreaToDecorationsHint`, set in `ApplyMacWindowChromeHints`); window dragging, double-click maximize, and edge snap are still custom. Most of the implementation lives in `Praxis.Avalonia/Behaviors/WindowDragBehavior.cs` and `Praxis.Avalonia/Behaviors/MainWindowInteractionBehavior.cs`, because code-behind must stay free of app-specific logic.

The current macOS window behavior is the result of several attempted approaches:

1. Manual working-area maximize by setting `Position`, `Width`, and `Height` directly.
   This made double-click maximize appear to work at first, but it created fragile edge cases. After maximizing, manual resize could collapse the window into a very narrow shape or corrupt the shell bounds. Returning from pseudo-maximized states was also unreliable when the window was later moved or resized.
2. Small-offset manual resize after pseudo-maximize.
   We tried nudging the window a few pixels inside the working area before starting a resize. This did not fix the core issue because the window was still treated as a hand-built maximized rectangle, and resize math remained sensitive to display scale, grip direction, and the exact edge being dragged.
3. Post-resize clamping to the current working area.
   Clamping `Position`, `Width`, and `Height` after resize looked conservative, but it did not prevent the broken intermediate states. The bad geometry was already visible during the resize interaction.
4. One-shot suppression of the next snap after resize.
   This addressed a symptom where a window could snap back to maximized after being moved, but it did not solve the maximize/resize geometry problem and risked interfering with otherwise-good double-click behavior.
5. Native `WindowState.Maximized` for normal maximize, plus explicit restore bounds.
   This is the adopted approach. Title-bar double-click and top-edge snap both enter `WindowState.Maximized` instead of synthesizing a maximized rectangle. Before maximizing, the behavior captures normal bounds. Restoring leaves `WindowState.Maximized`, then restores the captured normal bounds through `RestoreWindowBoundsWithinCurrentScreen`. This proved stable for repeated maximize/restore cycles, top-edge snap restore, and resizing after maximize.

Implementation rules that came out of this work:

- Do not emulate normal maximization on macOS by writing working-area `Position`, `Width`, and `Height` directly.
- Keep macOS FullScreen separate from normal maximize. The system's green button enters `WindowState.FullScreen`; title-bar double-click and top-edge snap use normal maximize.
- On macOS, clear `WindowDecorationProperties.ElementRole` from title-bar elements (`ClearMacTitleBarRoles`). On a titled window, Avalonia drags and toggles maximize itself on a double-click over a `TitleBar` element, which would run alongside `WindowDragBehavior` and toggle the window twice.
- Do not capture restore bounds when the window state changes to FullScreen. With the system's green button the window already has the screen's size by then, and macOS restores the previous frame on its own.
- Before normal maximize, capture restore bounds while the window is still normal.
- When leaving normal maximize, restore captured bounds explicitly and clear stale restore state. This also applies when Avalonia reports the window as `WindowState.Normal` while its bounds still match the macOS normal-maximized working area.
- Snap-to-top should only maximize when the pointer is at the top edge. A window that merely still touches the top edge after a resize or drag must not auto-maximize on release.
- Manual resize should clear normal maximize restore state, because resizing means the user is defining a new normal window geometry.

### Known Windows Editor Focus Issue
The Avalonia editor modal still has an unresolved Windows-only focus instability around the `ButtonText` text box. The expected behavior is:

- Existing-button edit opened by middle-clicking a placement-area button: put the caret at the end of `ButtonText`.
- Existing-button edit opened by middle-clicking a Dock button: put the caret at the end of `ButtonText`.
- Existing-button edit opened by right-clicking a placement-area or Dock button and choosing Edit: put the caret at the end of `ButtonText`.
- New-button creation opened by right-clicking the placement area: initialize `Arguments` from the clipboard and select all `ButtonText`.
- New-button creation opened from the create button: place the button at the center of the current visible placement viewport and select all `ButtonText`.

The new-button select-all path has been stable. The existing-button caret-at-end path on Windows has intermittently fallen back to a caret at the start. Several Windows-specific workarounds were attempted and then removed because they created worse behavior:

1. Delaying editor opening after the initiating pointer input.
   This reduced some races, but it did not eliminate the caret occasionally moving to the start.
2. Tracking a Windows-only editor focus mode (`CaretAtEnd` versus `SelectAll`).
   This made open paths explicit, but it did not solve the underlying focus/caret race.
3. Starting a `DispatcherTimer` when `IsEditorOpen` became true and repeatedly reapplying `Focus()`, `SelectionStart`, `SelectionEnd`, and `CaretIndex`.
   This sometimes repaired the caret after open, but it also repeatedly fought normal user focus movement.
4. Suppressing `ModalButtonTextEntry` pointer hit testing during an initial stabilization window.
   This blocked delayed opener clicks, but it introduced a regression where focus could be pulled back to `ButtonText` after the user moved focus elsewhere.
5. Adding a staged async stabilization sequence that reapplied focus/selection at multiple delays up to several seconds.
   This still did not fully stabilize the Windows caret behavior and made the focus-stealing regression more noticeable, including during new-button creation.

Because these approaches caused the modal to snap focus back to `ButtonText` when users clicked other fields or action buttons, all Windows-specific `ButtonText` focus handling has been removed from `MainWindowInteractionBehavior`. The current implementation uses the same simple initial-focus path on Windows and macOS: focus `ButtonText`, select all only for new buttons, otherwise set the caret to the end once.

Future work should avoid reintroducing repeated focus timers or pointer hit-test suppression on `ButtonText`. If this issue is revisited, prefer investigating Avalonia TextBox focus/caret ordering on Windows, modal overlay focus scope behavior, or a smaller change at the editor-open command/model boundary.

### Placement Area Performance
Scrolling redraws the whole placement area every frame, so the cost of one launcher button is multiplied by every button on screen.

- `MainModel` puts only buttons near the viewport in `VisibleButtons`: they enter within `ViewportMargin` and leave only beyond the larger `ViewportRetentionMargin`. Keep that gap, or scrolling back and forth rebuilds the same controls.
- Do not put `BoxShadow` on launcher or Dock buttons. Avalonia draws each one through an offscreen filter, even with zero blur. Use the `praxis-button-shadow` border.
- Do not declare tooltip content inline in the button template. Bind `ToolTip.Tip` to the button and let the template in `PseudoAcrylicTheme.axaml` build it when the tip opens.
- Converters used by launcher buttons take brushes from `SharedBrushes`, so an unchanged color does not restart the background transition.

### Build
```bash
dotnet restore Praxis.slnx
dotnet build Praxis.slnx -c Debug
dotnet build Praxis.Avalonia/Praxis.Avalonia.csproj -c Release --nologo
dotnet test Praxis.Tests/Praxis.Tests.csproj -c Release --nologo
```

## 日本語

### 目的
このガイドは現在の Praxis v2 Avalonia 構成を説明します。テスト固有の手順は [`TESTING_GUIDE.md`](TESTING_GUIDE.md) を参照してください。

### 技術スタック
- UI/App: Avalonia desktop (`Praxis.Avalonia`)
- Core logic / model state: .NET class library (`Praxis.Core`)
- Persistence: SQLite data layer (`Praxis.Data`)
- Tests: xUnit (`Praxis.Tests`)
- MVVM tooling: `CommunityToolkit.Mvvm`
- Versioning: `version.json` + Nerdbank.GitVersioning

### アーキテクチャ
- `Praxis.Core.Models.MainModel` が command/search text、launcher button、recent button、status state を所有します。
- `Praxis.Core.Models.LauncherButtonModel` はボタンごとの状態を持ち、UI 非依存の値だけを公開します。
- `Praxis.Core.Services.ILauncherButtonRepository` により、Core は storage-neutral のまま Avalonia app から launcher button、Dock 順、選択中のテーマ、launch log 用の SQLite を使えます。
- `Praxis.Core.Services.IStateSyncNotifier` により、複数ウィンドウ間の launcher-button 変更通知を service contract の背後に置きます。Avalonia app は現在 `FileStateSyncNotifier` を使い、app data directory の小さな `buttons.sync` signal file を更新します。
- `Praxis.Data.Repositories.SqliteLauncherButtonRepository` が DB schema migration と launcher button 永続化を担当します。
- `Praxis.Avalonia.ViewModels.MainWindowViewModel` は薄く保ち、`MainModel`、Model 操作へ委譲する command、外部変更時に Model へ reload を依頼する state-sync subscription だけを公開します。
- `Praxis.Avalonia.Views.MainWindow` の code-behind はアプリ固有ロジックを持たず、XAML を直接読み込むだけにします。
- Behavior、Converter、Theme、Platform service は UI infrastructure logic を持ってよいです。
- OS 別のコマンド実行は `ILauncherExecutionService` などの service contract の背後に置きます。

### プロジェクト構成
- `Praxis.Avalonia/Views/` - Avalonia window と画面
- `Praxis.Avalonia/Behaviors/` - フレームレスウィンドウのドラッグなどの UI infrastructure behavior
- `Praxis.Avalonia/Converters/` - Core enum から Avalonia 型への UI 専用変換
- `Praxis.Avalonia/Themes/` - アクリル風ライト/ダークテーマ。Windows では shell の色味を実際のアクリル背景に重ねるため、Avalonia の `WindowDrawnDecorations` が塗る不透明な背景も透明化する。macOS では behavior が XAML の `Transparent` より先に `AcrylicBlur` を要求し、shell は半透明の macOS 用の色味を使う。behavior はネイティブのウィンドウの背景色を透明にし、各 `NSVisualEffectView` に 8 px の角丸の `maskImage` を設定する。背後をぼかす blur はレイヤーの切り抜きを無視するため。タイトルバー付きのウィンドウは角丸と輪郭線をシステムが描くので、macOS では shell 自身の角丸、輪郭線、ハイライトはなくしている。コントロールの色と影は Light / Dark の `ThemeDictionaries` にある `Praxis*` トークンで定義し、`DynamicResource` で参照する。トークンは必ず両方の辞書に定義する。ランチャーボタン、候補、ステータスの塗り色は `Converters/` で決める
- `Praxis.Avalonia/Services/` - コマンド/既定アプリ起動、macOS Dock icon 設定、ファイルベース state sync などの app-local desktop service
- `Praxis.Core/Models/` - UI 非依存の状態 Model / record
- `Praxis.Core/Logic/` - 純粋な policy / resolver
- `Praxis.Core/Services/` - platform/service contract
- `Praxis.Data/Entities/` - v1 table 名と互換の SQLite entity
- `Praxis.Data/Repositories/` - SQLite repository 実装
- `Praxis.Data/Storage/` - platform-aware な app data path 解決

### 現在の移行状態
Avalonia アプリは起動時に SQLite から launcher button を読み込み、上部 command field から登録済み command を実行し、読み込んだ launcher record から command suggestion を作り、作成/編集/実行/移動/削除した launcher record を SQLite に書き戻し、配置領域のランチャーボタンクリックから昇格した Dock 順と launch log を保存し、desktop execution service で直接コマンドまたは既定アプリ起動を行います。Command field と Dock button からの実行は Dock への昇格や並び替えを行いません。旧 MAUI アプリプロジェクトは削除済みです。

launcher-button 編集、ドラッグ/複数選択 wiring、テーマモード切り替え、app-local な複数ウィンドウ間 launcher-button 同期は再導入済みです。`MainModel` は、他のウィンドウで record が変更または削除された状態で編集を保存しようとした場合に競合を検出し、Avalonia の競合ダイアログ向けに Reload / Overwrite / Cancel の状態を公開します。外部変更は editor が開いていなければ即時 reload し、editor が開いている間は reload を遅延します。`MainModel` はテーマの変更時に選択中のテーマを保存し、外部変更の reload 時に読み直すため、開いている他のウィンドウにも反映されます。`App` はメインウィンドウの作成前に保存済みのテーマを読み込みます。`SelectedTheme` を `RequestedThemeVariant` に変換するのは `App` だけです。runtime error-log 書き込みは今後の移行対象であり、View ではなく共有 service abstraction の背後に戻します。

data layer は既存の `praxis.db3` と互換で、同じ app data directory に既存の `praxis.db` がある場合も開きます。現在の schema migration は launcher DB を `PRAGMA user_version = 5` へ進めます。

### macOS ウィンドウの知見
macOS の Praxis v2 は、コンテンツをタイトルバーまで広げつつ、閉じる・最小化・フルスクリーンにはシステム標準のボタンを使います(`ApplyMacWindowChromeHints` で `WindowDecorations.Full` と `ExtendClientAreaToDecorationsHint` を設定)。ウィンドウのドラッグ、ダブルクリック最大化、端への snap は引き続き独自実装です。code-behind にアプリ固有ロジックを書かない方針のため、実装の大半は `Praxis.Avalonia/Behaviors/WindowDragBehavior.cs` と `Praxis.Avalonia/Behaviors/MainWindowInteractionBehavior.cs` に置きます。

現在の macOS window 挙動は、次の試行錯誤を経て決めたものです。

1. `Position`、`Width`、`Height` を直接設定する working area 擬似最大化。
   最初はダブルクリック最大化が動いているように見えましたが、境界条件が脆くなりました。最大化後に手動リサイズすると、ウィンドウが極端に細くなったり、shell bounds が壊れたりしました。擬似最大化後に移動やリサイズを挟むと、元のサイズへの復帰も不安定でした。
2. 擬似最大化後の手動リサイズ開始時に数 px だけ内側へずらす案。
   working area 境界から少し外してからリサイズすれば安定するか試しました。しかし、根本的には手作業で作った最大化矩形のままであり、display scale、つかんだ辺、角の種類にリサイズ計算が影響され続けるため、解決にはなりませんでした。
3. リサイズ後に current working area へ clamp する案。
   `Position`、`Width`、`Height` をリサイズ後に制限するのは保守的に見えましたが、壊れた中間状態がリサイズ操作中にすでに見えてしまうため、不十分でした。
4. リサイズ後の次回 snap だけを抑止する案。
   リサイズ後にウィンドウを少し動かして放すと再最大化する症状には関係しましたが、最大化/リサイズ時の geometry 崩れは直せませんでした。また、正常に動いていたダブルクリック挙動へ干渉するリスクがありました。
5. 通常最大化は native の `WindowState.Maximized` を使い、復帰矩形だけ明示管理する案。
   これを採用しています。タイトルバーダブルクリックと上辺 snap は、working area へ `Position`/`Width`/`Height` を直接貼り付けるのではなく `WindowState.Maximized` に入ります。最大化前に通常時の bounds を保存し、復帰時は `WindowState.Maximized` を解除してから `RestoreWindowBoundsWithinCurrentScreen` で保存済み bounds へ戻します。この方式で、最大化/復帰の反復、上辺 snap からの復帰、最大化後のリサイズが安定しました。

この作業から得た実装ルール:

- macOS の通常最大化を、working area の `Position`、`Width`、`Height` 直書きで再現しない。
- macOS FullScreen と通常最大化は分ける。システム標準の緑ボタンは `WindowState.FullScreen`、タイトルバーダブルクリックと上辺 snap は通常最大化を使う。
- macOS ではタイトルバー要素の `WindowDecorationProperties.ElementRole` を外す(`ClearMacTitleBarRoles`)。タイトルバー付きのウィンドウでは、`TitleBar` 要素上のダブルクリックで Avalonia 自身もドラッグと最大化の切り替えを行うため、`WindowDragBehavior` と二重に切り替わってしまう。
- window state が FullScreen に変わった時点で復帰用 bounds を保存しない。システム標準の緑ボタンではその時点ですでに画面サイズになっており、元の枠は macOS 自身が復元する。
- 通常最大化に入る前に、window が通常状態のうちに復帰用 bounds を保存する。
- 通常最大化から戻るときは、最大化状態を解除したうえで保存済み bounds を明示復元し、古い復帰状態を消す。Avalonia が `WindowState.Normal` と報告していても、bounds が macOS の通常最大化 working area と一致している場合は同じ復元経路を使う。
- 上辺 snap は pointer が上端にある場合だけ通常最大化する。リサイズやドラッグ後に window の上辺がたまたま画面上端に残っているだけでは、放した瞬間に再最大化してはいけない。
- 手動リサイズはユーザーが新しい通常サイズを定義する操作なので、通常最大化の復帰状態をクリアする。

### Windows 編集モーダルの未解決フォーカス課題
Avalonia 編集モーダルには、Windows のみ `ButtonText` テキストボックス周辺で未解決のフォーカス不安定性があります。期待挙動は次のとおりです。

- 配置領域の既存ボタンを中央クリックして編集モーダルを開く場合、`ButtonText` 末尾に caret を置く。
- Dock の既存ボタンを中央クリックして編集モーダルを開く場合、`ButtonText` 末尾に caret を置く。
- 配置領域または Dock の既存ボタンを右クリックし、Edit から編集モーダルを開く場合、`ButtonText` 末尾に caret を置く。
- 配置領域を右クリックして新規作成モーダルを開く場合、clipboard から `Arguments` を初期入力し、`ButtonText` を全選択する。
- 新規追加ボタンから新規作成モーダルを開く場合、現在表示中の配置 viewport の中央に button を置き、`ButtonText` を全選択する。

新規作成時の全選択は安定しています。一方、Windows の既存編集時に `ButtonText` 末尾へ置いた caret が、まれに先頭へ戻る問題が残っています。これに対していくつかの Windows 専用対策を試しましたが、より悪い副作用が出たため削除しています。

1. 起点となる pointer input が落ち着くまで editor open を遅延する案。
   一部の race は減りましたが、caret が先頭へ戻る事象は解消しませんでした。
2. Windows 専用の editor focus mode (`CaretAtEnd` / `SelectAll`) を保持する案。
   open 経路ごとの意図は明確になりましたが、根本の focus/caret race は解消しませんでした。
3. `IsEditorOpen` が true になった時点で `DispatcherTimer` を開始し、`Focus()`、`SelectionStart`、`SelectionEnd`、`CaretIndex` を繰り返し再適用する案。
   開いた直後の caret を修復できる場合はありましたが、通常のユーザー操作によるフォーカス移動と競合しました。
4. 初期安定化 window 中に `ModalButtonTextEntry` の pointer hit testing を抑止する案。
   遅れて届く opener click の影響は抑えられましたが、ユーザーが他のフィールドやボタンへフォーカスを移しても `ButtonText` に戻される regression を生みました。
5. 数秒間にわたり段階的に focus / selection を再適用する async stabilization 案。
   Windows の caret 挙動は完全には安定せず、新規作成時も含めて `ButtonText` にフォーカスを奪い返す副作用が目立ちました。

このため、`MainWindowInteractionBehavior` から Windows 専用の `ButtonText` focus 処理はすべて削除しています。現在は Windows / macOS 共通の単純な初期フォーカス処理だけを使います。すなわち、`ButtonText` に focus し、新規作成時だけ全選択し、通常編集時は一度だけ末尾に caret を置きます。

今後この課題を再調査する場合も、`ButtonText` に対する繰り返し focus timer や pointer hit-test 抑止を戻すのは避けてください。Avalonia の Windows TextBox における focus/caret 適用順、modal overlay の focus scope、または editor open command/model 境界でのより小さい変更を調べる方針が望ましいです。

### ボタン配置領域の性能
スクロール中は毎フレーム配置領域全体を再描画するため、launcher button 1 個のコストが画面上の個数分だけ効きます。

- `MainModel` は viewport 付近のボタンだけを `VisibleButtons` に入れます。`ViewportMargin` 以内で追加し、それより広い `ViewportRetentionMargin` を超えたときだけ外します。この差をなくすと、往復スクロールのたびに同じ control を作り直します。
- launcher button と Dock button に `BoxShadow` を付けないでください。Avalonia は blur が 0 でも 1 つずつ offscreen filter を通して描画します。代わりに `praxis-button-shadow` の Border を使います。
- tooltip の中身を button template に直接書かないでください。`ToolTip.Tip` には button を bind し、表示時に `PseudoAcrylicTheme.axaml` の template で生成します。
- launcher button 用の converter は `SharedBrushes` から brush を取得します。色が変わらないときに背景の transition が再開するのを防ぎます。

### ビルド
```bash
dotnet restore Praxis.slnx
dotnet build Praxis.slnx -c Debug
dotnet build Praxis.Avalonia/Praxis.Avalonia.csproj -c Release --nologo
dotnet test Praxis.Tests/Praxis.Tests.csproj -c Release --nologo
```

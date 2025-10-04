# DisplaySwitch アプリ仕様書 (SPEC)

## 概要
Windows の表示モード切替 (DisplaySwitch.exe: Internal/External/Clone/Extend) を簡単に操作し、常にウィンドウを内蔵 (Intel) 側へ表示するユーティリティ。トレイ常駐、設定永続化、表示先ディスプレイ固定、診断表示、TopMost 切替などを提供。

## 目的要件
- 内蔵 (Intel) 側に常にウィンドウを表示（拡張時でも NVIDIA 側に行かない）
- 拡張時はトレイ移行を抑止してウィンドウ維持
- 起動時の自動トレイ移行秒数や動作の調整
- 内蔵/拡張のみのシンプル UI モード
- 設定の永続化と即時反映

## 主な機能
- 内蔵/外部/複製/拡張のワンクリック切替（`DisplaySwitch.exe` 実行）
- 制限モード（内蔵/拡張のみ）時はボタンを横並び 2 つに配置
- 拡張 (/extend) 実行時は
  - 直ちに `ShowAndCenter()` で内蔵側中央に表示
  - 起動直後の自動トレイ移行タイマーを停止
  - 拡張モードの間はトレイ移行抑止
- 表示先ディスプレイの固定（`\\.\\DISPLAYx` を指定）
- TopMost (常に手前) の切替（既定 OFF）
- 起動時自動トレイ移行の待ち時間（0/1/2/3/5/10 秒）
- 起動時に「内蔵のみ」へ自動切替（既定 OFF）
- 独自アイコン `app.ico` の自動読込 + 再読み込みメニュー
- ヘルプに診断情報（列挙ディスプレイ、Primary、推定 GPU）

## アーキテクチャ
- プロジェクト: `DisplaySwitch`
- 主要クラス: `MainForm` (`DisplaySwitch/MainForm.cs`)
- 依存 API
  - `DisplaySwitch.exe` (Windows 標準): 表示モード切替
  - `SystemEvents.DisplaySettingsChanged`: ディスプレイ構成変更検知
  - `EnumDisplayDevices` (user32.dll): アダプタ/モニタ列挙
  - `SetWindowPos` (user32.dll): ウィンドウ位置の強制設定

## UI/UX
- トレイアイコン常駐、ダブルクリックでウィンドウ再表示
- トレイ右クリック → 設定メニュー
- 制限モード時はボタンを横並び 2 つ（内蔵/拡張）
- それ以外は 2x2（内蔵/外部/複製/拡張）

## 設定項目（トレイ → 設定）
- モードを 内蔵/拡張 のみに制限（チェック）
- 起動時に 内蔵のみ へ自動切替（チェック）
- 起動時自動トレイ移行の待ち時間（0/1/2/3/5/10 秒）
- 常に手前に表示 (TopMost)（チェック）
- アイコンを再読み込み
- 表示先ディスプレイを固定（`\\.\\DISPLAYx` 一覧 + 固定しない）

## キーボードショートカット（グローバル）
- Ctrl+Alt+1: 内蔵のみ (Internal)
- Ctrl+Alt+4: 拡張 (Extend)
- 制限 ON 時は Ctrl+Alt+2（外部）と Ctrl+Alt+3（複製）は無効

## 表示先決定ロジック
1. 固定先 (`_pinnedDeviceName`) が設定されていれば最優先
2. それ以外は `GetInternalScreen()` の検出結果
   - `EnumDisplayDevices` で列挙し、モニタ名 `\\.\\DISPLAYx\\Monitor0` などを `\\.\\DISPLAYx` に正規化
   - 優先順位: Intel Primary → Intel 任意 → 非 NVIDIA Primary → 非 NVIDIA 任意
3. 最後に `Screen.PrimaryScreen` へフォールバック
4. 座標反映は `SetWindowPos` を使用して強制移動

## トレイ移行の抑止条件
- 起動直後の自動トレイ移行タイマー中でも、`/extend` 実行時は `CancelStartupAutoHide()` で停止
- 拡張モード中は `_suppressTrayForExtend = true` でウィンドウを隠さない

## 設定の永続化
- 保存先: `%LOCALAPPDATA%/DisplaySwitch/settings.json`
- 項目:
  - `LimitToInternalExtend` (bool)
  - `AutoSwitchToInternalOnStartup` (bool)
  - `AutoHideDelayMs` (int)
  - `ForceTopMostEnabled` (bool)
  - `PinnedDeviceName` (string?)
- 読込: `MainForm` コンストラクタ冒頭 `LoadSettings()`
- 保存: 値変更時 `SaveSettings()`、終了時 `OnFormClosing`

## 例外・エラー処理
- `DisplaySwitch.exe` が見つからない場合はエラーダイアログ表示
- Win32 呼び出しは try/catch で握りつぶし（UI 停止防止）
- 設定ファイルが壊れてもデフォルト継続

## 既定値
- 自動トレイ移行: 5 秒
- 起動時「内蔵のみ」自動切替: OFF
- 制限モード（内蔵/拡張のみ）: ON
- TopMost: OFF

## ビルド/配布
- .NET 8 Windows
- `dotnet build -c Release`
- 配布フォルダに `app.ico` を置くと独自アイコン適用

## 将来拡張
- 操作ログの永続化（モード切替、表示先、座標、時刻）
- GUI 設定画面の追加
- 診断情報に詳細（解像度、座標、周波数）

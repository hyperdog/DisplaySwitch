# DisplaySwitch チャット要点サマリ

## ゴール
- 内蔵（Intel）側ディスプレイに常にウィンドウを表示したい（拡張時でもNVIDIA側に行かない）
- トレイ移行や UI を希望どおり制御したい
- 設定をメニューから変更でき、既定値や永続化も行いたい
- 独自アイコンの利用

## 実装した主な機能
- 内蔵/拡張のみの制限トグル（既定ON）
  - 制限ON時はボタンを横並び2つ（内蔵/拡張）。外部/複製を非表示、ショートカットも無効化。
- 起動時の自動トレイ移行の待ち時間をメニューで秒指定（0/1/2/3/5/10s）
  - 既定は 5 秒
- 起動時に「内蔵のみ」に自動切替（任意、既定OFF）
- 拡張（Extend）時の挙動
  - 直ちに内蔵側中央へ `ShowAndCenter()`
  - 起動直後の自動トレイ移行を停止
  - 拡張モードの間はトレイ移行を抑止
  - ディスプレイ構成変更イベントでも再センタリング＆ウィンドウ維持
- 表示先ディスプレイの固定（Pinned）
  - 設定 → 表示先ディスプレイを固定 から `\\.\\DISPLAYx` を指定
  - 固定時は必ずその画面へ表示（拡張時にNVIDIA側がPrimaryでも強制）
- TopMost トグル（既定OFF）
- 独自アイコン（`app.ico`）の自動読込＋再読み込みメニュー
- 診断情報の表示（ヘルプ）
  - `Screen.DeviceName` と (Primary) フラグ、推定GPU(INTEL/NVIDIA/OTHER)

## 内蔵側検出ロジックの強化
- `EnumDisplayDevices` のモニタ名（例: `\\.\\DISPLAY1\\Monitor0`）からサフィックスを除去し、
  `Screen.DeviceName`（`\\.\\DISPLAYx`）と正確に一致させて紐付け
- 優先順位: Intel プライマリ → Intel 任意 → 非NVIDIA プライマリ → 非NVIDIA 任意

## 設定の永続化
- 保存先: `%LOCALAPPDATA%/DisplaySwitch/settings.json`
- 永続化対象:
  - `_limitToInternalExtend`（内蔵/拡張のみ制限）
  - `_autoSwitchToInternalOnStartup`（起動時に内蔵のみへ自動切替）
  - `_autoHideDelayMs`（起動時の自動トレイ移行の待ち時間）
  - `_forceTopMostEnabled`（常に手前に表示）
  - `_pinnedDeviceName`（表示先ディスプレイ固定）

## メニュー構成（トレイ → 設定）
- モードを 内蔵/拡張 のみに制限（チェック）
- 起動時に 内蔵のみ へ自動切替（チェック）
- 起動時自動トレイ移行の待ち時間（0/1/2/3/5/10 秒）
- 常に手前に表示 (TopMost)（チェック）
- アイコンを再読み込み
- 表示先ディスプレイを固定（`\\.\\DISPLAYx` 一覧＋「固定しない」）

## ショートカット
- Ctrl+Alt+1: 内蔵のみ（Internal）
- Ctrl+Alt+4: 拡張（Extend）
- 制限ON時は Ctrl+Alt+2/3（外部/複製）は無効

## 既定値（現在）
- 自動トレイ移行: 5秒
- 起動時「内蔵のみ」自動切替: OFF
- 内蔵/拡張のみ制限: ON
- TopMost: OFF

## 既知の注意
- 固定先ディスプレイを設定すると、拡張時に外部(NVIDIA)がPrimaryでも固定先へ必ず表示されます
- `app.ico` を実行ディレクトリに置くと独自アイコンが適用されます

## 今後の拡張候補
- 操作ログ（モード切替・表示先・時刻など）を `%LOCALAPPDATA%/DisplaySwitch/log.txt` に記録
- 設定のUI（専用ウィンドウ）
- 診断情報に解像度や座標なども追加

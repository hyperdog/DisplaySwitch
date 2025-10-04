# DisplaySwitch (C# WinForms)

Windows 標準の `DisplaySwitch.exe` を呼び出して、ディスプレイ出力をワンクリックで切り替える軽量デスクトップアプリです。

- 内蔵のみ: `/internal`
- 外部のみ: `/external`
- 複製: `/clone`
- 拡張: `/extend`

## 特徴

- 小さなウィンドウに 4 ボタン（Internal / External / Clone / Extend）
- システムトレイ常駐（右クリックメニューからも同機能を実行）
- OS 標準の `C:\\Windows\\System32\\DisplaySwitch.exe` のみを起動
- 権限昇格、レジストリ変更、自己更新、ネットワーク通信は一切なし

## 動作要件

- Windows 10/11
- .NET SDK 8.0 以降（ビルドする場合）

## ビルドと実行

1. コマンドプロンプトまたは PowerShell を開きます。
2. プロジェクトフォルダへ移動します。
   ```powershell
   # カレントディレクトリをプロジェクトに（IDE・エクスプローラからでもOK）
   cd C:\Users\hyper\Documents\Windsurf_projects\DisplaySwitch
   ```
3. ビルドします。
   ```powershell
   dotnet build -c Release
   ```
4. 実行します。
   ```powershell
   dotnet run -c Release
   ```
   もしくは `bin\Release\net8.0-windows\DisplaySwitch.exe` を直接起動します。

## 使い方

- ウィンドウの 4 つのボタンから、切り替えたいモードをクリックします。
- システムトレイのアイコンを右クリックしても同様のメニューが表示されます。
- トレイアイコンをダブルクリックするとウィンドウが前面に表示されます。

## セキュリティ/AV 対策メモ

- 本アプリは OS 標準の `DisplaySwitch.exe` を引数付きで起動するだけです。
- 権限昇格・レジストリ変更・自己更新・外部通信を行いません。
- ソースは短く、難読化なし。AV に誤検出されにくい構成です。
- 企業環境などで AV ポリシーが厳しい場合は、ソースからビルドして利用することを推奨します。

## ライセンス

- 個人利用前提のサンプル。必要に応じてカスタマイズしてください。

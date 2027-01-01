# Suito - 出納帳 -

Suito は、主に現金出納の管理を目的とした Windows 用の家計簿ソフトです。

![メイン画面](doc/mdocs/img/image01.png)

## 特長

- 財布、銀行口座、カードなど、帳簿を分けて管理できます。
- 費目を自由に追加、変更でき、月ごとに費目別の合計を表示します。
- 1年分の費目別の集計表を表示し、表計算ソフトに貼り付けられる形でコピーできます。
- 定期券やパソコン、自動車のような特別な支出を、年間の集計から除くことができます。
- 帳簿ごとに小数桁数を設定でき、外貨の帳簿も作れます。
- データはお使いのPCの中だけに保存します。

## 動作環境

- Windows 11(64ビット版)
- [.NET 10 デスクトップランタイム](https://dotnet.microsoft.com/ja-jp/download/dotnet/10.0)(x64)

## インストール

[Releases](../../releases) から `Suito-Installer.msi` をダウンロードして実行してください。

「WindowsによってPCが保護されました」と表示された場合は、「詳細情報」をクリックし、「実行」を選んでください。インストーラーにデジタル署名を付けていないために表示されるものです。

## 使い方

[マニュアル](doc/mdocs/index.md)をご覧ください。インストール後は、画面の「ヘルプ」からも開けます。

## ビルド

.NET 10 SDK が必要です。

```
dotnet build Suito/Suito.csproj -c Release
```

インストーラーも作成する場合は、Visual Studio 2026 に拡張機能「Microsoft Visual Studio Installer Projects」を追加し、`Suito.slnx` を Release 構成でビルドしてください。`Installer/Release` に `Suito-Installer.msi` ができます。

マニュアルを変更した場合は、`doc/mdocs/index.md` を編集してから `doc/mbuild` で `make` を実行し、HTML を作り直します([Pandoc](https://pandoc.org/) と make が必要です)。

## ライセンス

[修正BSDライセンス(3条項BSDライセンス)](LICENSE.txt)です。

使用しているライブラリのライセンスは [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) をご覧ください。

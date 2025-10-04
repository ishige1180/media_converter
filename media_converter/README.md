# Media Converter

オーディオファイルと画像ファイルを相互に変換するWebアプリケーションです。色彩とオーディオ特性の独自のマッピングアルゴリズムを使用して、音声を視覚的に表現したり、画像から音声を生成したりできます。

## 機能

- **音声→画像変換**: WAVファイルから画像を生成
- **画像→音声変換**: JPEG/PNG画像からWAVファイルを生成
- **可逆変換**: 高精度なマッピングによる可逆的な変換をサポート
- **リアルタイム変換**: Webインターフェースによるリアルタイム変換

## 技術スタック

### バックエンド
- .NET 8.0 (C#)
- ASP.NET Core Web API
- NWaves (音声処理)
- SixLabors.ImageSharp (画像処理)

### フロントエンド
- React 18 (TypeScript)
- Tailwind CSS
- Craco (Create React App Configuration Override)

## セットアップ

### 前提条件
- .NET 8.0 SDK
- Node.js 18+
- npm または yarn

### バックエンド
```bash
cd backend/MediaConverter.API
dotnet restore
dotnet run --urls=http://localhost:3001
```

### フロントエンド
```bash
cd frontend
npm install
npm start
```

アプリケーションは http://localhost:3000 でアクセス可能です。

## プロジェクト構造

```
media_converter/
├── backend/
│   ├── MediaConverter.API/          # Web API プロジェクト
│   ├── MediaConverter.Core/         # コアロジックライブラリ
│   └── TestReversibility/           # 可逆性テストプロジェクト
├── frontend/                        # React フロントエンド
├── storage/                         # ファイルストレージ
├── mdfile/                          # ドキュメント
└── 成果物/                          # サンプル変換結果
```

## 使用方法

1. Webインターフェースにアクセス
2. 変換したいファイル（音声または画像）をアップロード
3. 変換タイプを選択
4. 「変換」ボタンをクリック
5. 結果をダウンロード

## アルゴリズム

このプロジェクトでは、独自の色彩マッピングアルゴリズムを使用しています：

- **音声→画像**: 音声の周波数特性をHSV色空間にマッピング
- **画像→音声**: ピクセルの色情報から音声波形を再構成
- **可逆変換**: 高精度な数値マッピングによる情報の保持

## ライセンス

このプロジェクトはMITライセンスの下で公開されています。
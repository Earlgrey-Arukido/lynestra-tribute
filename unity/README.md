# Unity プロトタイプ：雰囲気ワールド＋刀

LYNESTRA の雰囲気（黒 × 深紅 × 橙の火明かり）を核にした、VR ダンジョンアクションの
最初のプロトタイプ。暗い石の大聖堂風ホールの中で、刀を掴んで的ダミーを斬ることができる。

- 片手持ち／両手持ちの切り替え（両手剣の派生としての刀）
- 振りの速さがそのまま威力になる（ゆっくり触れただけでは斬れない）
- 速く振ると刃の軌跡エフェクトが出る
- 的はダメージでぐらつき、倒れるとしばらくして復活する

ネットワーク・敵AI・移動手段（テレポート等）はまだ無い。シングル段階の第一歩。

> ⚠ **実機未検証です。** このコードはまだ実PC（Cosmos Elite）で動かしたことがありません。
> 初回起動そのものがテストになります。刀の向きや明るさは、実機で見ながら調整する前提です。

## 動作環境

- Unity **2022.3.22f1**
- Windows PC ＋ SteamVR ＋ VIVE Cosmos Elite（他の OpenXR 対応ヘッドセットでも可）
- パッケージ：XR Interaction Toolkit **2.5.x**、OpenXR Plugin
- レンダーパイプライン：**Built-in Render Pipeline**（Standard シェーダー前提。URP では色が崩れます）

## セットアップ手順

### 1. Unity プロジェクトを作る

Unity Hub で新規プロジェクトを作成。テンプレートは
**「3D (Built-In Render Pipeline)」** を選ぶ（URP / HDRP ではない方）。

### 2. パッケージを入れる（順番が大事）

**先にパッケージ、後でファイルコピー。** 逆にするとコンパイルエラーになる。

Window > Package Manager で以下をインストール：

1. **XR Interaction Toolkit**（2.5.x）
   - インストール後、Package Manager の Samples タブから
     **Starter Assets** もインポートしておく（コントローラーの入力設定が入っている）
2. **OpenXR Plugin**

### 3. OpenXR を有効化する

Edit > Project Settings > XR Plug-in Management：

- PC タブで **OpenXR** にチェック
- OpenXR の設定画面で、Interaction Profiles に
  **HTC Vive Controller Profile** を追加する（Cosmos Elite のコントローラー用。これが無いと手が追跡されない）
- Render Mode は **Single Pass Instanced** のままでOK

SteamVR 側でも、SteamVR 設定 > OpenXR で
「SteamVR を OpenXR ランタイムに設定」しておくこと。

### 4. スクリプトをコピーする

このリポジトリの `unity/Assets/Editor` と `unity/Assets/Scripts` フォルダを、
Unity プロジェクトの `Assets/` フォルダの中にコピーする。
（エクスプローラーでコピーしてOK。Unity が自動で読み込む）

### 5. XR Origin を追加してシーンを生成する

1. シーンを開く（SampleScene でOK）
2. メニュー **GameObject > XR > XR Origin (VR)** で VR 用リグを追加する
3. メニュー **Lynestra > 雰囲気シーンを生成** を実行する
   - ホール・松明・窓光・刀・的ダミーが自動で作られる
   - XR Origin は開始位置へ自動で移動する
4. シーンを保存する（Ctrl+S）

### 6. Play して VR に入る

ヘッドセットを被って Play ボタンを押す。
開始位置から奥の祭壇を向いた状態で、目の前の台座に刀が置いてある。

## 操作方法

| 操作 | 動作 |
|---|---|
| グリップボタン | 刀を掴む／離す |
| もう片方の手でもグリップ | 両手持ちになる（両手の位置関係で刃の向きが決まる） |
| 速く振る | 的にダメージ。速いほど威力が高い |
| ゆっくり触れる | 斬れない（速度不足） |

ダメージ量と的の残りHPは Console ウィンドウに表示される。
的は HP が 0 になると倒れて、約2.5秒後に復活する。
移動手段はまだ無いので、ルームスケールで歩ける範囲で遊ぶ想定（的は近めに配置済み）。

## 調整ポイント

Inspector で変えられる主な値：

- **Katana（KatanaController）**
  - `Grip Rotation Offset Euler`：手に対する刀の向きの補正。刀の向きが変に感じたらここを調整（初期値 -90, 0, 0）
  - `Min Swing Speed`：斬れる最低速度（初期値 2.5 m/s）
  - `Damage Per Speed` / `Max Damage`：威力の係数と上限
- **TargetDummy**：`Max Hp`、`Respawn Delay`
- **霧の濃さ**：Window > Rendering > Lighting > Environment の Fog Density（初期値 0.028）
- **松明の明るさ**：各 TorchLight の Intensity（初期値 1.4）
- **全体の暗さ**：Lighting > Environment の Ambient Color

シーンを作り直したくなったら、もう一度「Lynestra > 雰囲気シーンを生成」を実行すれば
確認ダイアログの後に再生成される（手で調整した配置は消えるので注意）。

## トラブルシューティング

- **コンパイルエラーが出る**
  パッケージより先にスクリプトをコピーした可能性が高い。
  XR Interaction Toolkit 2.5.x と OpenXR Plugin が入っているか確認する。
  XRI 3.x では API が変わっているため、このコードは 2.5.x 前提。
- **ヘッドセットに画面が出ない／真っ暗**
  Project Settings > XR Plug-in Management で OpenXR が有効か、
  SteamVR が OpenXR ランタイムに設定されているか、ケーブル接続を確認。
  シーンに XR Origin (VR) が無い場合も VR 表示にならない。
- **コントローラーが追跡されない／手が見えない**
  OpenXR の Interaction Profiles に HTC Vive Controller Profile が追加されているか確認。
  XRI の Starter Assets（入力設定）がインポート済みかも確認。
- **刀が掴めない**
  XR Origin (VR) のコントローラーに Direct Interactor が付いているか確認
  （メニューから追加した場合は標準で付いている）。グリップボタンで掴む。
- **刀の向きがおかしい**
  KatanaController の `Grip Rotation Offset Euler` を調整する。
  コントローラーの機種ごとに「掴んだときの手の向き」の定義が違うため、
  初期値が合わないことは普通にある。
- **シーンが暗すぎる／明るすぎる**
  Lighting > Environment の Ambient Color と Fog Density、
  松明（TorchLight）の Intensity を調整。
  生成時に既存の Directional Light は月明かり程度まで落としている。
- **的が斬れない**
  振りが遅いと当たらない仕様（`Min Swing Speed` 以上必要）。
  Console にダメージログが出るかで判定できる。

## ファイル構成

```
unity/
├── README.md                              … このファイル
└── Assets/
    ├── Editor/
    │   └── AtmosphereSceneBuilder.cs      … 雰囲気シーン自動生成（メニュー Lynestra > 雰囲気シーンを生成）
    └── Scripts/
        ├── KatanaController.cs            … 刀（片手/両手持ち・振り速度ダメージ・軌跡）
        ├── TargetDummy.cs                 … 的（HP・ぐらつき・復活）
        └── TorchFlicker.cs                … 松明の炎のゆらぎ
```

生成時に `Assets/Lynestra/Materials/` へマテリアルが自動作成される。
モデルやテクスチャなどの外部アセットは一切使っていない（全てプリミティブ）。

## 既知の注意点

- XR Interaction Toolkit **2.5.x** の API 前提
  （`selectMode` / `trackPosition` / `interactorsSelecting` など）。
  XRI 3.x へ上げるときは要確認。
- 刀の向き補正（grip offset）の初期値は Cosmos Elite 実機で未確認。
- 両手持ちのとき、下の手の位置が柄にぴったり合う保証はない
  （主手の位置に刀を合わせる簡易方式）。
- 当たり判定は刃先と刃の中ほどの2点の線分判定。
  刃の根元付近で当たった場合は判定されないことがある。

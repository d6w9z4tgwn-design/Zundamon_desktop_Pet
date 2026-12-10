# Zundamon Desktop Pet — Behind Desktop Icons Edition

Windows 10 / 11 のデスクトップで、ずんだもん Live2D を

**壁紙より前 / デスクトップアイコンより後ろ**

に表示する版です。

今回ユーザーから提供されたずんだもんモデルの `runtime` 一式も `Assets/Models/Zundamon/runtime/` に含めています。
Live2D Cubism SDK for Unity 本体は含めていません。

---

## この版のレイヤー構成

```text
通常のアプリウィンドウ
────────────────────────
透明な入力シールド（必要な瞬間だけ）
────────────────────────
デスクトップアイコン
  📁  📄  🗑️
────────────────────────
ずんだもん Live2D
────────────────────────
壁紙
```

### アイコンとずんだもんが重なった場合

デスクトップアイコンを優先します。

- カーソルがアイコン上 → 入力シールドを隠す → アイコンをクリックできる
- カーソルが「ずんだもんだけ」の上 → 入力シールドを出す → ずんだもんを掴める
- マウス移動への視線・驚き反応 → 常時有効

Explorer の `SysListView32` に対して `LVM_HITTEST` を行い、
カーソル直下にデスクトップアイコンがあるかを判定します。

もし Explorer へのヒットテスト初期化に失敗した場合は、
デスクトップ操作を壊さないよう **直接ドラッグ操作を自動的に無効化** します。
マウス追従などの非クリック反応はそのまま動きます。

---

# 最短の実行手順

## 1. Unity Hub をインストール

Unity Hub と Unity Editor を用意してください。

新規プロジェクトは **Universal 2D / URP** を推奨します。

Windows exe を作るため、Unity Editor のモジュールとして次のどちらかも入れてください。

```text
Windows Build Support (IL2CPP)
```

または

```text
Windows Build Support (Mono)
```

---

## 2. Unity プロジェクトを作成

Unity Hub:

```text
New project
→ Universal 2D
```

例:

```text
Project Name: ZundamonDesktopPet
```

---

## 3. Live2D Cubism SDK for Unity を入れる

Live2D 公式から **Cubism SDK for Unity** を取得し、作成したUnityプロジェクトへ導入してください。

Cubism SDK / Cubism Core のライセンス条件は Live2D 公式の条件に従ってください。

導入後、プロジェクト内に例えば次のような Live2D 関連ファイルが存在すればOKです。

```text
Assets/
└─ Live2D/
```

---

## 4. このパッケージの Assets をコピー

このZIPを展開し、

```text
ZundamonDesktopPetBehindIcons/
└─ Assets/
```

の中身を、Unityプロジェクトの

```text
ZundamonDesktopPet/
└─ Assets/
```

へコピーします。

最終的におおよそ次の構成になります。

```text
ZundamonDesktopPet/
└─ Assets/
   ├─ Live2D/
   │  └─ ... Cubism SDK ...
   │
   ├─ DesktopPet/
   │  ├─ Editor/
   │  └─ Scripts/
   │
   └─ Models/
      └─ Zundamon/
         ├─ MODEL_ReadMe.txt
         └─ runtime/
            ├─ zundamon.model3.json
            ├─ zundamon.moc3
            ├─ zundamon.physics3.json
            ├─ zundamon.cdi3.json
            ├─ zundamon.2048/
            ├─ expressions/
            └─ motions/
```

この版にはモデル `runtime` がすでに入っているため、以前のように `zundamon_ja.zip` を別途コピーする必要はありません。

---

## 5. Unity にモデルをインポートさせる

Unityへ戻ると Asset Import が走ります。

Project ウィンドウから

```text
Assets/Models/Zundamon/runtime/zundamon.model3.json
```

を確認してください。

Cubism SDK が正常なら、Live2Dモデル用のPrefab/アセットが生成されます。

---

## 6. ずんだもんを Scene に置く

生成されたずんだもんモデルを Hierarchy / Scene にドラッグします。

例:

```text
Hierarchy
├─ Main Camera
└─ Zundamon
   ├─ Drawables
   ├─ Parameters
   └─ ...
```

一番上の `Zundamon` Root GameObject を選択します。

---

## 7. 自動セットアップ

Unity上部メニューから

```text
Tools
→ Zundamon Desktop Pet
→ Setup Selected Model
```

を実行します。

これで以下が追加されます。

```text
ZundamonHitArea
ZundamonDragController
ZundamonNaturalBehavior
DesktopPetWindowManager
DesktopPetWindow
```

---

## 8. Windows向け Player Settings を適用

```text
Tools
→ Zundamon Desktop Pet
→ Apply Recommended Player Settings
```

を実行します。

主に次を設定します。

```text
Run In Background = ON
Fullscreen Mode = Windowed
Resizable Window = OFF
Fullscreen Switch = OFF
```

---

## 9. Unity Editor で動作確認

Unity上部の ▶ Play を押します。

EditorではWindowsデスクトップへの埋め込みは行いませんが、

- マウスを見る
- 目→顔→体の遅れ
- 瞬き
- 撫で反応
- 驚き
- 眠気
- ドラッグ

などのモデル挙動を確認できます。

---

# 10. Windows exe を作る

Unityの

```text
File
→ Build Profiles
```

を開きます。

Platform:

```text
Windows
```

Architecture:

```text
x86_64 / Intel 64-bit
```

にします。

Scene がBuild対象に含まれていることを確認し、

```text
Build
```

を押します。

例:

```text
Build/
├─ ZundamonDesktopPet.exe
├─ UnityPlayer.dll
└─ ZundamonDesktopPet_Data/
```

---

# 11. 実行

```text
ZundamonDesktopPet.exe
```

をダブルクリックします。

Windows Buildでのみ、UnityウィンドウをExplorerのデスクトップ階層へ移動します。

正常なら表示順は

```text
デスクトップアイコン
        ↓ 前

     ずんだもん
        ↓ 後

       壁紙
```

になります。

ChromeやVS Codeなど通常のアプリを開くと、そのアプリはずんだもんより前に表示されます。
つまり「常に最前面のマスコット」ではなく、**本当にデスクトップ面に住むタイプ**です。

---

# 操作

## マウス移動

ずんだもんが目 → 顔 → 体の順でカーソルを追います。

## 頭の上で左右にマウスを往復

撫で判定になります。

## 急激にマウスを近くで動かす

驚き反応になります。

## 左ドラッグ

デスクトップアイコンがない部分でずんだもんを掴んで移動します。

アイコンと重なっている場所では、**アイコンが優先**されます。

## F8

デスクトップ階層への埋め込みを再実行します。

Explorerの状態変更後など、表示がおかしくなった場合に使います。

## F9

直接操作用の入力シールド ON / OFF。

OFFにしてもマウス追従・驚きなどは動きます。

## Esc

終了します。

---

# 生き物っぽさの調整

`Torso reactions` で胴体の感情反応・呼吸の振幅・肩すくめの強さを調整できます。
撫でたときはカーソル方向へ胴体を傾け、驚いたときは反対方向へ動かして肩をすくめます。
追加の反応はドラッグ中に抑制します。物理演算が使う `ParamBodyAngleX2/Y2/Z2` と
`ParamBodyAngley3` は直接上書きせず、入力側の胴体パラメータを動かします。

反応の時間差と余韻を追加しました。撫でた笑顔・頬・ハートは徐々に変わり、
驚きは笑顔より優先されます。繰り返す刺激には慣れ、時間を空けると回復します。
眠気からの復帰も滑らかになります。詳細な根拠・調整値・確認方法は
[BEHAVIOR_RESEARCH.md](BEHAVIOR_RESEARCH.md) を参照してください。

`ZundamonNaturalBehavior.cs` では主に以下を行います。

```text
目    SmoothDamp の smoothTime = 0.045 秒
顔    SmoothDamp の smoothTime = 0.18 秒
体    SmoothDamp の smoothTime = 0.42 秒
```

さらに

- 小さなサッカード
- ランダム瞬き
- 二度瞬き
- 視線移動・驚きのあとに起こるイベント瞬き
- 速さと左右差を毎回変える非対称瞬き
- 上下の視線へ追従するまぶた
- 呼吸
- 小さな体揺れ
- 放置中のランダムなしぐさ（うなずき・首かしげ・重心移動）
- 視線を外して戻す・控えめな伸び
- Perlinノイズによる非周期的な姿勢の微変化
- しぐさに連動する興味・考え中・安堵の眉／口／チークの微表情
- 長時間放置時のゆっくりした船こぎ

各動作の待機時間・継続時間・強さは `ZundamonNaturalBehavior` の Inspector から調整できます。
初期値は、頻繁で大きなアニメーションよりも、控えめな視線・姿勢変化を優先する設定です。

既存Sceneに設定済みのモデルは、Rootを選択して以下を実行すると新しい調整値を一括で適用できます。

```text
Tools
→ Zundamon Desktop Pet
→ Apply Human-Like Tuning to Selected Model
```
- カーソル速度による視線先行
- ドラッグ慣性
- 撫でによる笑顔・頬・ハート
- 急なマウス移動への驚き
- 放置後の視線 wander
- 長時間放置時の眠気

を合成しています。

---

# デスクトップアイコン優先の仕組み

WindowsのデスクトップアイコンはExplorerの ListView (`SysListView32`) として管理されています。

本プロジェクトでは、カーソルがずんだもん上へ来たときだけ、
Explorer側のListViewへ `LVM_HITTEST` を行います。

```text
カーソル
   ↓
ずんだもん上？
   ├─ No → 何もしない
   │
   └─ Yes
        ↓
   デスクトップアイコン上？
        ├─ Yes → アイコンを優先
        │          入力シールドOFF
        │
        └─ No  → ずんだもんを優先
                   入力シールドON
```

Explorerは別プロセスなので、`LVHITTESTINFO` 用の小さなメモリ領域をExplorer側へ確保してヒットテストします。

---

# 既知の制限

## Windows専用

デスクトップレイヤー操作部分は Win32 API を使用しているため Windows 10 / 11 向けです。

## Explorer内部の WorkerW を利用

「アイコンの背面」への埋め込みにはExplorerの `WorkerW` / `Progman` 階層を利用します。
`WorkerW` を生成するための `0x052C` メッセージはWindowsの公開API仕様として保証されたものではありません。
Windowsの将来の変更で挙動が変わる可能性があります。

## Explorer再起動

Explorer自体を再起動した場合は、ペットも一度終了して再起動するのが最も確実です。
F8の再アタッチでも復帰できる場合があります。

## DPI / 拡大率

Windowsのディスプレイスケーリング、特に複数モニターで異なるDPIを使う構成では、位置がずれる可能性があります。
現在の版はまずプライマリモニター1枚を基準にしています。

## マルチモニター

初版はプライマリディスプレイ向けです。
仮想デスクトップ全体にまたがる完全マルチモニター対応は別途拡張が必要です。

---

# ファイル構成

```text
ZundamonDesktopPetBehindIcons/
├─ README.md
├─ ALL_SOURCE.md
└─ Assets/
   ├─ DesktopPet/
   │  ├─ Editor/
   │  │  └─ ZundamonDesktopPetSetup.cs
   │  └─ Scripts/
   │     ├─ DesktopPetWindow.cs
   │     ├─ DesktopInputShield.cs
   │     ├─ DesktopIconHitTester.cs
   │     ├─ DesktopInteractionState.cs
   │     ├─ NativeMouse.cs
   │     ├─ EdgeButton.cs
   │     ├─ ZundamonHitArea.cs
   │     ├─ ZundamonDragController.cs
   │     └─ ZundamonNaturalBehavior.cs
   │
   └─ Models/
      └─ Zundamon/
         ├─ MODEL_ReadMe.txt
         └─ runtime/
            └─ ... Live2D runtime files ...
```

---

# ライセンス

- ずんだもんモデル: 同梱 `Assets/Models/Zundamon/MODEL_ReadMe.txt` の条件を確認してください。
- Live2D Cubism SDK / Cubism Core: Live2D公式のライセンス条件を確認してください。
- このスターターのC#コード: ユーザー自身のプロジェクト内で自由に編集できるよう、ソースをすべて同梱しています。

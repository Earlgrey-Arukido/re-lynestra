# Roblox アバター（キャラクター）システム調査 — UnityでNPC・敵キャラクターを作る際の参考

調査日: 2026-12-06（JST）。主にRoblox公式 Creator Hub ドキュメント（create.roblox.com/docs）を一次情報とし、公式ドキュメントのミラー／Roblox公式 creator-docs GitHub、および二次資料で補完した。各事実に `verified live`（調査用ブラウザで公式ページを直接確認）／`index`（検索インデックス経由）の別を付す。

## Summary

- Robloxのキャラクターは **1つの `Model`（= UnityのルートGameObject相当）＋ その直下の `Humanoid`（キャラクターコントローラ＋ステートマシン＋体力）＋ パーツ群（`MeshPart`/`Part`）＋ 関節（従来は `Motor6D`、現在は条件により `AnimationConstraint`）** で構成される。
- リグは **R6（見えるパーツ6個・関節6個）** と **R15（見えるパーツ15個・関節15個）** の2系統。Unityで再現するならR15の階層が標準的なヒューマノイド骨格（腰→胸→頭、肩→肘→手首、股→膝→足首）にそのまま対応する。
- 寸法の基準: **1 stud = 0.28 m**、クラシックなブロック体型は **約5 studs ≒ 1.4 m**、デフォルト移動速度 `WalkSpeed = 16 studs/s ≒ 4.48 m/s`、パス探索のデフォルト `AgentRadius=2 / AgentHeight=5 studs`。
- NPCの定石は「StudioのRig Generatorでダミー（Rig）を出す → サーバーScriptから `Humanoid:MoveTo`（直進）または `PathfindingService` のウェイポイント列を `MoveTo`／`Move` で追う」。Unityでは NavMeshAgent + AnimatorController への置き換えが素直に対応する。
- **未確認／注意点**は末尾に集約した。特に「R15ブロックリグ各パーツの正確なSize」は二次資料間で値が食い違うため、公式値としては未確認である。

---

## Findings

### 1. アバターの基本構造: CharacterモデルとHumanoid、R6とR15

**Character = Model**
- 公式: 「Robloxでは、キャラクターとは動いたり意思疎通したり環境と相互作用する `Model`（humanoidかどうかを問わない）」であり、プレイヤーキャラクターとNPCの2種がある。NPCはプレイヤー用アバターほど完全な構成を必要とせず、「メッシュが1〜2個と `Humanoid` だけのModel」でも基本動作が成立する。 — https://create.roblox.com/docs/en-us/characters （verified live, 2026-12-06）
- プレイヤー用アバター（プラットフォームアバター）に必須の構成として公式が挙げるもの: 標準命名の **15個のMeshPart**、標準命名・階層の **リギングアーマチュア（標準R15で必須の可動関節15個、高度なR15では最大37個追加可能）**、`Humanoid`、最低17ポーズの `FaceControls`、15個の `WrapTarget`（レイヤード衣装の変形先）、**19個のAttachmentポイント**。 — 同上（verified live）

**Humanoid の役割**
- `Humanoid` はModelにキャラクターとしての機能を与える特殊オブジェクト。歩行・ジャンプ・アイテム装備・環境との相互作用、名前／体力の頭上表示、歩行・ジャンプ・水泳などの移動ステートへのアクセスを提供する。 — https://create.roblox.com/docs/en-us/characters （verified live）／ https://create.roblox.com/docs/en-us/characters/appearance （verified live）
- Humanoidが前提とする構造（公式API説明のミラー）: Humanoidは常に `Model` の子であり、そのModelは `BasePart` と `Motor6D` のアセンブリであることが期待される。アセンブリのルートパーツは **`HumanoidRootPart`** という名前でなければならない。`Head` という名前のパーツが胴体パーツに直接／間接に接続されていなければならない。 — https://robloxtutor.net/docs/humanoid （index。Creator Hub原文のミラー、出典表記あり）
- Unity対応づけ: `Humanoid` ≒ CharacterController + Animator + HP/ステート管理を1コンポーネントにまとめたもの、`HumanoidRootPart` ≒ ルートの移動・物理担当オブジェクト（後述）。

**R6 vs R15**

| 項目 | R6 | R15 |
|---|---|---|
| 見えるパーツ数 | 6 | 15 |
| パーツ名 | `Head`, `Torso`, `Left Arm`, `Right Arm`, `Left Leg`, `Right Leg`（スペース入り） | `Head`, `UpperTorso`, `LowerTorso`, `LeftUpperArm/LeftLowerArm/LeftHand`, `RightUpperArm/RightLowerArm/RightHand`, `LeftUpperLeg/LeftLowerLeg/LeftFoot`, `RightUpperLeg/RightLowerLeg/RightFoot`（スペースなし） |
| Headの接続先 | `Torso` に接続されていないとHumanoidが即死する | `UpperTorso` に接続されていないとHumanoidが即死する（`Humanoid.RequiresNeck=false` で回避可という二次情報あり） |
| 関節数 | 6（下記） | 15（次節） |
| 外観の付け方 | `CharacterMesh` オブジェクトでパーツ外観を差し替え | パーツ自体を直接組み立てる |
| スケーリング | スケール系プロパティの影響を受けない | Humanoid内の `NumberValue`（HeightScale等）で動的にリスケール可能。各肢に `OriginalSize`（Vector3Value）が自動生成される |
| 識別 | `Humanoid.RigType = Enum.HumanoidRigType.R6` | `Enum.HumanoidRigType.R15` |

出典: https://robloxtutor.net/docs/humanoid （index、公式ミラー）、https://roblox.fandom.com/wiki/Character （index）

**関節のつなぎ方（Motor6D / Weld）**
- `Motor6D` は2つの `BasePart`（`Part0`=親側、`Part1`=子側）を「アニメーション可能な関節」として接続する。`C0` がPart0側のオフセット、`C1` がPart1側のオフセット（C0から差し引かれる）、`Transform` が現在のアニメーションによるオフセットで、Animatorが毎フレーム書き込むのは `C0/C1` ではなく **`Transform`** の方（手動でポーズを変える場合もTransform推奨）。関節は通常、親パーツ（Part0）側の子として配置される。 — https://robloxtutor.net/docs/motor6d （index、公式ミラー）
- 対して `Weld` / `WeldConstraint` は相対姿勢を固定するだけの関節で、アニメーションでは動かない。使い分けの目安（二次資料）: 「相対的に動かないもの→Weld/WeldConstraint、 애니메ーションで動くもの→Motor6D」。アクセサリの装着にはWeldが使われる（第3節）。 — https://vi3w.in/guides/roblox-weld-vs-motor6d （index）
- **重要な新動向（公式ミラーに明記）**: Avatar Joint Upgrade が有効な場合（新規体験ではデフォルト）、**R15プレイヤーキャラクターは Motor6D ではなく `AnimationConstraint` でスポーンする**。関節名やAnimatorによる駆動は同じで、`Part0/Part1/C0/C1` の代わりに `Attachment0/Attachment1` を使う。既存のNPCモデルが自動変換されるわけではない、という二次解説もあるため、Unity再現の観点では「関節＝名前付きジョイント＋Transformで駆動」という抽象で捉えるのが安全。 — https://robloxtutor.net/docs/motor6d （index、公式ミラー）、https://gamers.wiki/en/games/roblox/guides/roblox-avatar-joints-animationconstraint-vs-motor6d （index）
- R6の関節（6個、いずれもMotor6D。二次資料間で一致）: `RootJoint`（HumanoidRootPart→Torso、HumanoidRootPartの子）、`Neck`（Torso→Head）、`Right Shoulder` / `Left Shoulder`（Torso→各Arm）、`Right Hip` / `Left Hip`（Torso→各Leg）。後4者はTorsoの子。 — https://gist.github.com/Parihsz/e200bc669b1bcc0ba293ad5bcd2f4048 （index）、他

### 2. R15の各パーツ名と階層、標準の身長・プロポーション（スタッド単位）

**階層（関節ツリー）** — 関節名は「子パーツを動かす関節」で、関節は子パーツ側／親パーツ内に置かれる。公式仕様のリグ階層（Root → HumanoidRootNode → LowerTorso → …）と二次資料の関節表が一致する。

```
HumanoidRootPart (見えないルート, Size 2×2×1 が定説 ※index)
└─ LowerTorso        [関節: Root]
   ├─ UpperTorso     [関節: Waist]
   │  ├─ Head        [関節: Neck]
   │  ├─ LeftUpperArm  [LeftShoulder] → LeftLowerArm [LeftElbow] → LeftHand [LeftWrist]
   │  └─ RightUpperArm [RightShoulder] → RightLowerArm [RightElbow] → RightHand [RightWrist]
   ├─ LeftUpperLeg   [LeftHip] → LeftLowerLeg [LeftKnee] → LeftFoot [LeftAnkle]
   └─ RightUpperLeg  [RightHip] → RightLowerLeg [RightKnee] → RightFoot [RightAnkle]
```

出典: https://create.roblox.com/docs/avatar/character-bodies/specifications （verified live。階層として Root / HumanoidRootNode / LowerTorso / UpperTorso / Head / 各Upper・Lower・Hand/Foot を明記し、「LowerTorsoとRootの位置は 0,0,0」と規定）、https://www.npcmotion.com/blog/free-r15-rig （index。関節名対応表 Root/Waist/Neck/LeftShoulder/LeftElbow/LeftWrist/LeftHip/LeftKnee/LeftAnkle 等）

- 公式仕様上の注意: 書き出し用モデルでは「キャラクターは +Z を向き、+Y が上」「I-Pose / A-Pose / T-Pose で書き出す」ことが求められる（Blender/Maya→Studio取り込み時の規約。ゲーム内キャラクターの前方＝−Zという扱いとは文脈が異なるので混同注意）。 — https://create.roblox.com/docs/avatar/character-bodies/specifications （verified live）

**身長・プロポーション**
- **1 stud = 0.28 m**（Robloxの単位換算として二次資料が公式由来と明記）。 — https://simplified.media/guides/blender-roblox-scale （index）
- クラシック（ブロック体型）アバター: **約5 studs ≒ 1.40 m**。R6も概ね約5 studs。より人間的プロポーションの Rthro Normal は約5.75〜6.5 studs、Slender は約5.25〜6.25 studs、Classicマネキンは約4.75 studs、という整理もある。 — https://vi3w.in/guides/roblox-character-size-in-studs （index）、https://www.craftane.com/rblxtutorials/r6-vs-r15-roblox （index。「R6約5、R15約6〜6.5」という異なる言い方もあり、**体型パッケージ依存で一意ではない**点に注意）
- R6の内訳（定説、二次資料で一致）: 脚2 studs ＋ Torso 2 studs ＋ Head 1 stud ＝ 計5 studs。パーツSizeは Torso `2×2×1`、腕・脚 `1×2×1`、Head（Partとしては）`2×1×1`、HumanoidRootPart `2×2×1`。 — index（複数スクリプト系資料で一致。公式ページでの直接確認はできていないため「定説」扱い）
- 公式の「許容範囲」（カスタムボディ制作用のバウンディングボックス制限。標準リグの寸法そのものではない）: 全体で **幅 1.0〜8.0 / 長さ（高さ）4.0〜10.0 / 奥行き 0.5〜4.0 studs**。パーツ別最小は Head `0.5×0.5×0.5`、Arm `0.15×0.5×0.15`、Torso `0.4×0.65×0.4`、Leg `0.15×0.5×0.15`、最大は Head `3×3×3`、Arm/Leg `2×4.5×2`、Torso `4×4×4`。 — https://create.roblox.com/docs/avatar/character-bodies/specifications （verified live）
- 三角形数予算（公式、カスタムボディ用）: 合計 **10,742**（Head 4,000 / Torso（Upper+Lower）1,750 / 片腕 1,248 / 片脚 1,248）。UnityでローポリNPCを作る際の目安として妥当な水準。 — 同上（verified live）
- **R15ブロックリグ各パーツの正確なSizeは未確認**（次項「未確認」参照）。目安として二次資料には UpperTorso 約 `2×1.6×1`（別資料では約1.0高）、LowerTorso 約 `2×0.4〜0.8×1`、UpperArm/LowerArm `1×1.2×1`、Hand 高さ0.3〜0.6、UpperLeg/LowerLeg 各約1.2〜1.5、Foot 高さ約0.3、Head 実メッシュ約1.2前後、といった値が散見されるが資料間で食い違う。

### 3. アクセサリ（Accessory/Handle、帽子・武器等）の装着仕組み、Attachmentの役割

**構造**
```
Accessory（着用アイテム本体。AccessoryTypeを持つ）
└─ Handle（BasePart/MeshPart。名前は大文字小文字含め正確に "Handle"）
   └─ Attachment（装着先と同名のものが1つ。例: HatAttachment）
   └─ （メッシュ / SpecialMesh、レイヤード衣装の場合は WrapLayer）
```
- 公式API説明: 「AttachmentをAccessoryのHandleに入れ、その名前がキャラクターの肢体のAttachmentと一致すると、それらが接続する」。Accessoryは旧Hatシステムの後継で、R6／R15両対応。 — https://robloxapi.github.io/ref/class/Accessory.html （index）

**装着の仕組み（Humanoid:AddAccessory）**
- `Humanoid:AddAccessory(accessory)` を呼ぶと、エンジンは **AccessoryのHandle内Attachmentと同名のAttachmentをキャラクター側から探し**、見つかれば **HandleをそのAttachmentの親パーツに `Weld` で接続し、2つのAttachmentが同じ位置・姿勢を占めるようWeldを設定**する。見つからなければ、Accessoryはキャラクターの子にはなるが未装着のまま残る。Weldは通常サーバー側で生成される。 — https://robloxapi.github.io/ref-temp/class/Humanoid.html （index、公式API説明と同文がミラーにもあり）
- つまりAttachmentは「名前でマッチングされるソケット」であり、Unityで言えば **ボーン配下に置いた空のTransform（Socket）と、アイテム側の同名Socketを一致させて親子付け／固定する**仕組みに相当する。アイテム側Attachmentのローカル姿勢をずらすことで、被り位置・角度を調整する。

**キャラクター側の標準Attachment（R15、公式仕様の `_Att` 表記とStudio上の `…Attachment` 表記は同一対象）**

| パーツ | Attachment |
|---|---|
| Head | `HatAttachment`（頭頂寄り）, `HairAttachment`, `FaceFrontAttachment`, `FaceCenterAttachment` |
| UpperTorso | `BodyFrontAttachment`, `BodyBackAttachment`, `NeckAttachment`, `LeftCollarAttachment`, `RightCollarAttachment` |
| LowerTorso | `WaistFrontAttachment`, `WaistBackAttachment`, `WaistCenterAttachment`, `RootAttachment`（位置 0,0,0 必須） |
| LeftUpperArm / RightUpperArm | `LeftShoulderAttachment` / `RightShoulderAttachment` |
| LeftHand / RightHand | `LeftGripAttachment` / `RightGripAttachment` |
| LeftFoot / RightFoot | `LeftFootAttachment` / `RightFootAttachment` |

出典: https://create.roblox.com/docs/avatar/character-bodies/specifications （verified live。表は `Hat_Att` 等の書き出し用命名で掲載）、アクセサリ側の実使用名は https://nilo.io/articles/create-custom-roblox-accessories （index）等で一致確認。

- 剛性（リジッド）アクセサリ: 単一のAttachmentでスナップする曲がらないアイテム（帽子・髪・背中・肩・腰など）。対してレイヤードアクセサリ（3D衣装）はAttachmentではなく、ボディ側 `WrapTarget` と衣装側 `WrapLayer` のケージで体に沿って変形する。 — https://create.roblox.com/docs/en-us/characters （verified live）、https://create.roblox.com/docs/en-us/characters/appearance （verified live）
- **武器など手持ち物はAccessoryではなく `Tool`** が別系統: Tool直下に1つだけ `Handle` を置き、装備すると **R15ではRightHand、R6ではRight Arm** に接続される。持ち位置・角度は Toolの `Grip`（CFrame）プロパティで調整し、右手の `RightGripAttachment` が基準になる。 — https://vi3w.in/guides/roblox-tool-grip （index、公式toolsドキュメント要約と明記）、https://robloxapi.github.io/ref/class/Tool.html （index）

### 4. アニメーションの仕組み: AnimationTrack、Humanoid.Animator、デフォルトアニメーション

**再生パイプライン**
```
Animation（アセット参照。AnimationId = "rbxassetid://…" を持つだけのオブジェクト）
  └─ Animator:LoadAnimation(animation) → AnimationTrack（再生制御オブジェクト）
       track:Play(fadeTime=0.1, weight=1, speed=1) / Stop(fadeTime) / AdjustSpeed / AdjustWeight
       track.Priority / Looped / Length / TimePosition / GetMarkerReachedSignal(name) / Stopped 等
```
- `Animator` は Humanoid の子（非Humanoidリグでは `AnimationController` の子）に置かれ、読み込み・再生・複製（replication）を担う。`Humanoid:LoadAnimation` は非推奨で、現行は `Animator:LoadAnimation` を使う。 — https://simplified.media/guides/roblox-character-animation （index）、https://github.com/sentinelcore/roblox-skills/blob/main/roblox-animations/SKILL.md （index）
- アニメーション実体は KeyframeSequence（各関節のPoseの時系列）。Poseは関節名（＝パーツ名／Motor6D名）で対応付けられるため、**R6用クリップはR15に流用できない**（関節構成が違う）。 — index（複数資料で一致）
- **Priority（優先度）— 公式Enumの順序が正**: 高い順に **Action4 > Action3 > Action2 > Action > Movement > Idle > Core**。Coreが最下位（Enum値1000だが最弱。数値順で判断しないこと）。Roblox標準のデフォルトアニメーション／カタログバンドルは **Core** で再生され、開発者用は Idle（待機推奨）、Movement（歩行・走行・水泳・登り推奨）、Action（Idleと移動を上書きすべき行動推奨）を使う。同一関節では高優先度が勝ち、同優先度同士はWeightでブレンドされる。関節単位で解決されるため「下半身は歩行、上半身は攻撃」の重ね掛けが可能。 — https://robloxapi.github.io/ref/enum/AnimationPriority.html （index）、https://robloxtutor.net/docs/enum-animationpriority （index、公式ミラー）
  - ※二次資料の一部に「Idle < Movement < … < Core」と逆に書かれたものがあるが、公式Enum説明と矛盾するため採用しない（本報告が「食い違い」として明示する点）。

**デフォルトアニメーションのスロット構成（Animateスクリプト）**
- プレイヤーキャラクターには `Animate` というLocalScriptが入り、その子に状態ごとの `Animation` オブジェクト（フォルダ相当のStringValue＋Animation）がぶら下がる。IDを差し替えることでデフォルト動作を置換するのが公式手順（ServerScriptServiceのScriptから CharacterAdded 時に書き換える例が公式）。HumanoidDescription側にも Idle/Walk/Run/Jump/Fall/Swim/Climb 等のアニメーションIDプロパティがあり、外観と一緒に適用できる。 — https://github.com/roblox/creator-docs/blob/HEAD/content/en-us/animation/using.md （index、Roblox公式creator-docs）、https://create.roblox.com/docs/en-us/characters/appearance （verified live）

| スロット（Animate配下） | 中身 | 備考 |
|---|---|---|
| `run` | `RunAnim` | |
| `walk` | `WalkAnim` | |
| `jump` | `JumpAnim` | |
| `idle` | `Animation1`, `Animation2` | **2バリエーション**。再生確率は各 `Weight / その状態のWeight合計` で決まる（公式） |
| `fall` | `FallAnim` | |
| `swim` | `Swim` | |
| `swimidle` | `SwimIdle` | |
| `climb` | `ClimbAnim` | |
| （追加スロット、二
...[truncated 11023 chars]
# VR剣／近接ゲームの攻撃当たり判定（当たり判定）調査レポート

調査日: 2026-12-06 ／ 対象: Unity VR刀ゲーム（自前「刃セグメント vs 敵カプセル」のスイープ距離判定＋速度ゲート方式）の参考資料

## Summary（要旨）

- VR近接は大きく **(A) 物理シミュレーション型**（Blade & Sorcery、GORN、Hellsplit、Saints & Sinners）と **(B) アーケード／ルール型**（Until You Fall、Asgard's Wrath、Broken Edge、Swords of Gargantua）に分かれる。商業的に「手応え」と「悪用防止（wiggle/waggle対策）」を両立させているタイトルはほぼ例外なく **B寄りのハイブリッド**か、Aでも裏側にルールによるゲートを入れている。
- 技術的な共通項は驚くほど一致している: **①高速な刃のトンネリング対策としてのスイープ（前フレーム→現フレーム）判定、②接触点速度（手の速度ではなく刃のその点の速度）によるゲートとダメージスケール、③1振り1ヒット、④速度だけでなく「振りの大きさ／方向／刃の向き」を要求する anti-wiggle、⑤ヒット時のフィードバック（ハプティクス・音・スローモーション／短いヒットストップ）で「力覚の欠如」を補う**。
- 依頼元の現行方式（数学的セグメント×カプセルのスイープ＋速度ゲート）は、Unrealの定番「Melee Trace（ソケット間スイープ）」やオープンソース実装と同系統であり、**方向性としては主流派**。足りないのは主に「接触点速度」「刃筋（edge alignment）」「振り弧（arc）の成立条件」「ヒット後の再ヒット禁止ウィンドウ」の4点である可能性が高い。
- **正確な社内閾値を公開している大手タイトルはほぼ無い。** 数字が取れるのは (1) Bethesda系VRのINI設定、(2) チュートリアル／オープンソース実装、(3) ツールベンダーの実測値、に限られる。本レポートでは出典の格（公式開発者発言／実測／コミュニティ設定値）を明示して区別する。

---

## Findings

### 1. 主要VR近接タイトルとそのアプローチ

#### Blade & Sorcery（WarpFrog, Unity）— 物理型の代表格
- Unity製。「物理シミュレーションが戦闘を駆動し、武器は運動量（momentum）に基づいてダメージを与え、敵や表面を貫通する」、敵はフルラグドール。定型アニメーション攻撃は無い。
  - 出典（index）: https://en.wikipedia.org/wiki/Blade_%26_Sorcery
- **貫通（penetration）がダメージの中核**: Update 8で「貫通深度に応じたダメージ（damage relative to penetration depth）」「圧力による貫通（penetration using pressure）」「素材ごとの最大貫通深度」が実装された。つまり**構え無しでも刃を押し込むだけで刺さる**が、革鎧は通しにくく、板金鎧は貫通しない。
  - 出典（index, Steam公式ニュース）: https://store.steampowered.com/news/app/629730/view/1714118468075952051
  - 同ニュース解説: 「鎧は追加HPではない。貫通できるかどうかが素材カテゴリ（布／革／板金）とティアで決まる」「動的ダメージ＝貫通深度、最大貫通深度＝素材依存。そのため windup 無しで刃を肉に押し込む刺突が可能になった」
- 開発者KospYは当初マルチプレイPvPを試作したが、**「物理＋高レイテンシでは相手のパリィが成立せず面白くない」**こととVR人口の少なさで断念した（Q4参照）。
  - 出典（index, GamesBeatインタビュー）: https://gamesbeat.com/blade-sorcery-interview-one-developer-redefines-physics-for-vr-melee-combat/
- 公式の自己規定は「weightless, wiggle-sword combat の時代は終わった」「衝突は精細なヒットボックスで決まり、物体には重さがある」。
  - 出典（index）: https://www.taptap.io/app/284939

#### Blade & Sorcery: Nomad（Quest/PICO単体版）
- 同じゲーム性だが、**グラフィックス品質・物理シミュレーション品質・同時シミュレーション可能な敵数が低下**した別ビルド。
  - 出典（index）: https://en.wikipedia.org/wiki/Blade_%26_Sorcery
- WarpFrog公式モッディングWikiの最適化手法: LOD0を剥がしてLOD1を使用、VFX Graphが苦手なためAndroid版VFXはShurikenパーティクルに置換、テクスチャ解像度の手動削減、Android専用ルーム／敵／鎧の作成、ライトマップ共有など。「PCVRを先に作り、Nomadへ移植する。Nomad開発がPCVRに影響することは決して無い」
  - 出典（index, 公式Wiki）: https://kospy.github.io/BasSDK/Components/Guides/FAQ/AndroidFAQ.html
- Meta公式ブログでプロデューサーThe Baron: 「第一にシミュレーション、第二にゲーム。HPバーもステータスも人工的な制限も可能な限り排した」
  - 出典（index）: https://www.meta.com/blog/sharpen-your-sword-for-blade-and-sorcery-nomad-out-now-on-quest-2/?intern_source=blog&intern_content=releases-recap-november-1-5

#### Until You Fall（Schell Games）— アーケード型の代表格
- 物理ではなく**振り付け（choreography）型**: 敵には「シールド（ガード）メーター＋体力」があり、ガードを割るまでは体力ダメージが通らない。ガードブレイク後に**指定方向（画面上のオレンジ指示）へ振るとコンボの大ダメージ**。敵攻撃は表示された位置に武器を合わせてブロックする。
  - 出典（index, Road to VRレビュー）: https://roadtovr.com/until-you-fall-review-vr-hack-slash/
  - 出典（index）: https://www.uploadvr.com/until-you-fall-review/ — 「いわゆる waggle（手首を小刻みに振るだけ）戦法はガードシステムで防止される。ガードが満タンの敵は実質無敵」
- **開発者自身の設計開示（最重要）**: プロジェクトディレクターDave Bennettの開発日誌。
  - 「**より大きく／広く振るほどダメージが大きい**。だからプレイヤーに大きな振りを促す必要があった」
  - 「武器を振る**速度に対してフィードバックを明確に3段階 — small / standard / big — に区切った**。この努力量の閾値により、ファンタジーに没入する振り方を教えつつ、**強く／速く振り過ぎて怪我をするのを防いだ**」。フィードバックは音・グラフィックス・ハプティクスの3チャンネルで提示。
  - 「大きな／広い動きはVRカメラでトラッキングしやすく、プレイヤーの感覚も良く、外から見ても映える」
  - 出典（index, VRFocus開発日誌の転載）: https://vrarnews.com/details/the-pillars-of-rokar-finding-the-core-identity-of-until-you-fall-5fa2f3eff1e2f6e521f95631
  - 同内容の要約（index）: https://en.wikipedia.org/wiki/Until_You_Fall
- Jesse Schellの回顧: ブロックは「攻撃が来る場所が分かっている→そこへ素早く武器を運んで**止める**→筋肉の停止時のパルスが無意識に『コツン』という触感に感じられる」という **“止める動き”で疑似力覚を作る**設計。
  - 出典（index）: https://ssvar.ch/30th-times-the-charm-jesse-schell-reflects-on-3-decades-in-vr/

#### GORN（Free Lives）— 物理型＋「ぐにゃぐにゃ武器」
- プロデューサーAdone Kitching（PlayStation公式ブログ）: 「事前アニメーションには頼れない。**アリーナ内の全オブジェクト（敵含む）を常時シミュレーション**する」「重さを感じさせるため**武器に wobbliness（ぐにゃぐにゃのたわみ）を付けた**。重力や力の影響が目に見える」
  - 出典（index, 公式）: https://blog.playstation.com/archive/2020/05/05/over-the-top-gladiatorial-sim-gorn-bashes-onto-ps-vr-later-this-month
- レビュー側の解釈: 武器がゴム状に曲がることで「実手は止まらないのに仮想武器だけ止まる」乖離を吸収し、力覚フィードバックの欠如を補っている。
  - 出典（index）: https://www.theouterhaven.net/2019/07/gorn-vr-review-are-you-not-entertained/

#### Hellsplit: Arena（Deep Type Games, Unreal）
- 「physically correct combat system」を標榜する物理型。剣を壁に当てると跳ね返り、両手持ちが必要な重い剣は重さを真似る必要があり、**十分な力と正確さがあれば腕を切断できる**。パリィは「完全にオーガニックでコンピュータ支援なし」。全身アバターがプレイヤーの動きを鏡写しにする。
  - 出典（index, レビュー）: https://www.thevrgrid.com/hellsplit-arena/
- Steam公式アップデート履歴からも、刺突（stabbing）の改善、half-swording、環境物への刺突、武器を引き抜く動作など、**貫通系の挙動を継続的に作り込んでいる**ことが分かる（UE 4.24へ移行の記載あり）。
  - 出典（index）: https://store.steampowered.com/oldnews/?l=russian&feed=steam_community_announcements&appids=1039880&appgroupname=Hellsplit%3A+Arena&enddate=1609488000

#### Swords of Gargantua（Thirdverse / Yomuneco）— 中間型＋4人協力
- **「強く振るほどダメージが大きい」**、最大4人のクロスプラットフォーム協力プレイが売り。武器は敵に当たると**通り抜けずに止まる**（＝疑似的な抵抗表現）。コンボは敵体の指定点（緑サークル表示）を打つと追加ダメージ。武器は使うと鈍り、鞘に収めると回復する。
  - 出典（index）: https://babeltechreviews.com/swords-of-gargantua-vr-review/
  - 出典（index）: https://thegamingoutsider.com/2019/06/24/swords-gargantua-oculus-quest-review/chrisb/
  - 出典（index）: https://www.thevrgrid.com/swords-of-gargantua/ — 「コンボ以外では精密な一撃に報酬が無く、**waggle fest に堕ちることがある**」という批判も明記されている（＝速度スケールだけでは anti-wiggle として不十分だった事例）

#### The Walking Dead: Saints & Sinners（Skydance, Unreal Engine 4）— 物理型だが「チート」満載のハイブリッド
一次資料として最も濃い技術ブログ（Unreal公式、CTO Peter T. Akemann著）を全文確認した（verified live相当: browser_openで取得）。
- 出典: https://www.unrealengine.com/tech-blog/skydance-interactive-shows-how-it-injected-vr-physicality-and-melee-combat-in-the-walking-dead-saints-sinners
- 核心概念 **“visual haptics（視覚的ハプティクス）”**: 実手が仮想表面をすり抜けても、仮想手が障害物・重さ・衝撃に反応して見えれば脳は「感じた」と解釈する。
- **物理ハンド**: ゲーム内手は単一のPhysX剛体。実手は「マリオネット」として、線形PID＋四元数PID（積分項ゼロ＝臨界減衰振動子相当）のセットポイントを与える。PIDゲインはプレイヤーの体力／エネルギーでスケール。
- **重さのチート**: 「全物体に通用するPID係数は存在しなかった」。**保持物の慣性モーメントに比例した曲線でPID強度をスケール**（斧・剣のような長い物ほど強く）。銃などは質量を“cheat”して現実離れした操作性を優先。「プレイヤー体験は常にリアリズムに勝る」
- **近接**: 「鈍器は何でも、物理的衝撃をダメージイベント候補として解釈すればダメージ／ノックバックを与えられる（保持物も投擲物も）」。刃物は**どの部位が・どの角度からダメージを与えるかを指定する専用コライダ形状**を持つ。
- **刺突システム（刀／ナイフ設計に直結する最重要事例）**:
  1. 検出: 武器先端の周りに**大幅に拡大した衝突ボリューム**を置き、「刺せる表面に接触し、**その表面の法線方向に十分な速度**がある」場合に刺突開始。
  2. 開始: 必要ならプレイヤーに小さな前方移動バーストを与えて間合いを詰める（プレイヤーはほぼ気付かない）。武器と手を「有効な刺突になる最も近い位置・姿勢」にスナップし、武器軸方向のみ動ける拘束を作成、小ダメージを即時付与。
  3. 押し込み／引き抜き: **刺突方向への手の変位を「力」として解釈**し、最大深度まで刃が入る。**全深度まで入れるまで完全なダメージペイロードは発生しない**。押し込みと引き抜きで別の曲線を使う＝「表面下の抵抗感」。
  4. 安定化チート: 刺したまま体を引きずると拘束チェーン（手→小刀→頭→胴）がジッタするので、**刺突中はラグドールの質量を一時的に下げ、その分を保持武器に移す**（総質量は同じ、分布だけシミュレーション向きに）。
- 敵は active ragdoll（Physical Animation）で、ヒット反応アニメに満たない弱い刺激にも物理的に反応する。

#### Half-Life: Alyx（Valve）— 「なぜ剣（バール）が無いか」
- バールは約1.5年間存在したが削除された。理由は複合的:
  1. **力覚フィードバックの欠如**: プログラマRobin Walker（Kotaku）「プレイヤーは現実のバールのように視界外に保持するので、歩行中にドアなどに引っ掛けた」。対策として「脇に保持中は衝突を切る」「接触時にハプティクスでブザー」も試したが効果なし。
  2. **近接そのものが未解決**: バールを持つとプレイヤーは当然近接武器だと思うが「Valveは近接戦闘を満足いく形にできなかったので、Alyxは射撃専用にした」
  3. プレイヤーが自分をGordon Freemanだと思い込む問題。
  - 出典（index）: https://www.pcgamer.com/valve-cut-the-crowbar-from-half-life-alyx-in-part-because-players-kept-assuming-they-were-gordon-freeman/
- Jason Mitchell（UploadVR）: 「大きく硬い物を保持すると物理シミュレーションで起きることの多くが手に返ってこない。机を道具で叩く程度でも力覚が無い。**これは現行VRの強みではないので、そこに賭けなかった**」
  - 出典（index）: https://www.uploadvr.com/half-life-alyx-boneworks-physics/
- ゲーム内開発者コメンタリー（Matt Boone、二次引用）: 「バールは世界と敵に対してソリッドでなければならないと感じたが、それは厄介な物理課題を生んだ。**現実世界では何も止められないので、プレイヤーは簡単にバールを敵の中へ押し込めてしまう**。潜在的に大きなR&D課題に直面し、遠距離戦闘に再集中した」
  - 出典（index, コメンタリーの引用）: https://garyjkings.medium.com/half-life-alyx-a-game-uninterested-in-friction-80198721e93
- Kerry Davis: 近接は「論理的な次のステップ」だったが、実現には「数か月〜数年」が追加で必要だった。
  - 出典（index）: https://www.uploadvr.com/half-life-alyx-melee-combat/
- **含意**: 「ソリッドな武器を押し込める」問題は、依頼元の数学的判定（物理で押し戻さない）方式ではむしろ回避できる。ただしその代償として「押し込み刺突」を別途ルール化する必要がある（Saints & Sinners型）。

#### Broken Edge（Trebuchet）— 競技PvP 1v1剣戟（マルチプレイの最重要事例）
一次資料: Game Developer誌インタビュー（ゲームディレクターGuillaume Perreault-Roy）を全文確認。
- 出典: https://www.gamedeveloper.com/business/honing-the-virtual-reality-swordplay-of-pvp-dueller-broken-edge
- 設計目標は「**hyper-speed movements（wiggling等）を無効化する**」こと。自由に振れるが、精密で意図的な動きを要求し、一撃死があり得る。
- **レイテンシ対策が独特**:
  - 高速な実運動を入力とする以上、各プレイヤーのインスタンスで衝突結果が食い違う。対策は「知覚的＋ゲームデザイン的ツールの組合せ」で、**twitchyで過剰に速い動きより、意図的でよく考えた動きにインセンティブ**を与えた。
  - **“shadow-collisions”**: 半透明の刃の衝突表現を「衝突が起きた場所」に両者へ表示して整合感を担保する。ただし**刃がどれだけ深く切れたか（勝敗を決める量）は両インスタンスの平均**で決める。
  - レイテンシは “millisecond fog of war” であり、フェイントと読みのメタを増幅するものとして肯定している。
- **“one-way physics” 問題への回答**: VRでは「世界はプレイヤーに反応できるが、プレイヤー（アバター本人）に動きを強制できない」。伝統的ゲームの「押し戻し」が使えない。そこで**刃同士が当たると刃が衝突点で切断され、エネルギーの反発で両者が押し離される**仕組みにした（物理的激突のシミュレーションではなく「激突の満足感」を作る）。
- **重さの表現を逆転させた**: 一般的な「仮想手を実手から遅らせる」方式は「速く動くほど実手と仮想手が乖離し、速度・力・重さの全てが非同期に依存する」ので coherency を壊す、と批判。代わりに **Awaken（覚醒）: クラスの型（例: サムライの構え）を正しく演じる＝重さをロールプレイすると刃が強化される**「reinforcement（強化）モデル」を採用。1:1追従は絶対に崩さない。
- 体に触れれば即死、刃は衝突点で切れて短くなる（相手の刃を削るのが資源戦になる）、というルール自体が anti-wiggle として機能する。

#### Asgard's Wrath（Sanzaru / Oculus Studios）— ハイブリッドの明言
- EP Mike Doran: 「トップダウンの物理シミュレーションではない。物理に配慮してチューニングし、**剣を高速で小刻みにwiggleして多数ヒットを稼ぐような非現実的な行為を防ぐ**。ブロック、パリィ、**広い振り（broad swings）**が必要」
- 「**[シミュレーションによる]武器の遅れ（weapon delay）はやらない。感触が悪い。水の中で戦うようだ**。その代わり悪用を止めるチェックは大量に入れている。**手首をwaggleしてもタダではヒットしない**。『物理シミュレーションは戦闘を強化するために使うのであって、定義するためではない』」
  - 出典（index, Road to VR）: https://roadtovr.com/oculus-teases-asgards-wrath-combat-dismemberment/?ref=uploadvr.com

---

### 2. Unity/Unreal VR近接の共通技術

#### 2.1 トンネリングとスイープ／連続衝突
- 問題の大きさ（実測）: ツールHitForgeの計測では「速い一撃は30fpsではフレーム間に **30〜65cm** 移動する。武器のトリガーコライダは各フレームの位置しか見ないので、触れた対象の大半を取りこぼす」。実測の取りこぼし率: **通常トリガー 30fpsで最大62%、60fpsで28.1%** に対し、同ツールのスイープ方式は 0.75% / 0%。さらに「**直線スイープ（よくある対策）でも30fpsで最大4.3%取りこぼし、直近3フレームを通る曲線スイープでは1.3%**」。
  - 出典（index, ベンダー実測）: https://www.getly.store/product/hitforge-melee-hitboxes-from-your-attack-animations-for-unity-active-frames-weap
- Unity公式CCD: Discreteは物理ステップ時点のみ判定し高速物体はトンネルする。**Continuous / Continuous Dynamic** は sweep-based CCD（Time Of Impact）だが「**線形スイープに依存するため角運動を無視し、高速回転ではトンネルし得る**」— 剣はまさに角運動主体なので重要。**Continuous Speculative** は線形＋角運動でAABBを膨らませて接触を先取りする方式で「一般に sweep より安く、sweepが見逃す接触も拾う」が「ghost contact（実際には起きていない接触）」があり得る。Continuous Dynamicが最も高コスト。
  - 出典（index, Unity公式）: https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/physics-optimization/cpu/rigidbody-collision-modes
  - 出典（index, Unity公式マニュアル）: https://docs.unity.cn/2020.1/Documentation/Manual/ContinuousCollisionDetection.html
- Unreal側の定番は **Melee Trace**: 武器メッシュのソケット（柄〜切っ先）にトレース形状を持ち、攻撃ウィンドウ中、**前フレーム位置→現フレーム位置をスイープ**して「30FPSでも144FPSでも当たる」ようにする。形状は Sphere（拳・柄頭）／Capsule（1点の経路）／**Capsule Two Point（柄〜切っ先の刃）** から選ぶ。最初のフレームは位置記録のみで、スイープは「前サンプルが取れた」2フレーム目から始まる。
  - 出典（index）: https://www.rigbak.com/docs/soulslike-combat/melee-trace
  - UEフォーラムでも古典的解法として「剣のヒットボックスを球の列で定義し、各球を前位置から新位置へ shape-sweep する（横向きカプセルの列になる）」が提示されている。
    - 出典（index）: https://forums.unrealengine.com/t/get-sword-hit-effect-at-impact-location/55784
- **依頼元方式との対応**: 「刃セグメント（前ステップ）→（現ステップ）のスイープ＋敵カプセルとの最短距離」は、上記 Capsule Two Point トレースの数学版であり、PhysXのCCDに頼らない分 **回転（角速度）を自然に含められる**のが利点（Unity sweep CCDの弱点を回避している）。一方で直線補間である以上、超高速回転では HitForge の言う「3点曲線補間」ほどの精度は出ない — ただしVRの実振りでは通常問題になりにくい範囲。

#### 2.2 刃コライダ vs 数学的セグメントテスト
| 方式 | 長所 | 短所 |
|---|---|---|
| 刃に実コライダ＋Rigidbody（物理型） | 壁・盾・敵武器との相互作用が無料で付いてくる。パリィ／受け流しが自然 | ジッタ、押し込み、ソルバ不安定（Saints & Sinnersの質量チートが必要になる理由）。Questでは高コスト。調整が「物理パラメータ経由」で間接的 |
| トリガーコライダ＋OnTriggerEnter | 実装が簡単 | フレーム位置のみ＝トンネリング（上記62%） |
| 数学的セグメント×カプセル距離（依頼元方式）／CapsuleCast／トレース | 決定的・安価・回転に強い・「当たったかどうか」と「どれだけ深く／どの点で」を分離できる。ネットワーク再現性が高い | 壁や武器同士の「押し戻し」は別途ルール化が必要。刃の厚み／刃筋は自分で定義する |
- Unityの `Physics.CapsuleCast(point1, point2, radius, dir, dist)` は「カプセルを方向へスイープ」する公式APIで、数学的テストと物理コライダの橋渡しになる。ただし注意書きとして「カプセルが既に重なっているコライダは検出できない」。
  - 出典（index, Unity公式）: https://docs.unity3d.com:443/2017.1/Documentation/ScriptReference/Physics.CapsuleCast.html
- 実務ガイドの推奨も「ダメージを与える部位だけにコライダを置く（柄は除外）」: 柄まで含めると「当たっていないのに当たった感」が出る。
  - 出典（index）: https://deep-matrix.com/blog/designing-vr-melee-combat/

#### 2.3 物理ステップごとのサンプリングと接触点速度
- **手の速度ではなく接触点の速度を使う**のが定石。剛体であれば Unity の `Rigidbody.GetPointVelocity(worldPoint)` が「角速度を考慮した、その点の速度」を返す公式API。キネマティック／親子付けされた武器では Rigidbody.velocity が 0 になるため、**transform位置の差分から速度を自前サンプリング**する実装が一般的（下記チュートリアルコードもその方式）。
  - 出典（index, Unity公式）: https://docs.unity3d.com/2022.1/Documentation/ScriptReference/Rigidbody.GetPointVelocity.html
  - 出典（index, 実装解説）: https://nipsapp.com/how-to-make-a-vr-game-like-the-walking-dead/
- 刀への含意（物理的事実としての整理）: 切っ先ほど回転中心から遠く速度が大きい。したがって「手（柄）の速度でゲート」すると、(a) 手首の小刻みな動きでも切っ先は速くなり wiggle が通る、(b) 逆に根本での当ては過小評価される。**ゲートもダメージも「ヒットした刃上の点」の速度で評価する**のが、Saints & Sinnersの「法線方向速度」や各実装の共通形。
- サンプリング位置: 物理ステップ（FixedUpdate）で前回姿勢を保持し、現姿勢との間でスイープする。描画フレーム（90/120Hz）と物理（デフォルト50Hz）の差があるため、**物理ステップ基準で履歴を持つ**のがトンネリング対策の前提になる（HitForgeの実測はこの差が原因）。

#### 2.4 振りの弧・角度・刃筋の要求
- **方向指定コンボ**: Until You Fallはガードブレイク後に「指示方向への振り」だけを有効化（角度の一致がダメージ条件）。
- **突きの方向条件**: Saints & Sinnersは「表面法線方向の速度成分」が十分な場合のみ刺突開始（＝速度ベクトルと法線の内積条件）。
- **チュートリアル実装の具体形**: 速度方向と武器forwardの内積 `dot > 0.7`（≒45°以内）かつ速度が突き閾値以上で「stab」と分類しダメージ倍率を掛ける。
  - 出典（index）: https://nipsapp.com/how-to-make-a-vr-game-like-the-walking-dead/
- **刃筋（edge alignment）**: Saints & Sinnersは刃物コライダに「どの角度から当てるとダメージ特性が変わるか」を持たせている。フラットな叩き（峰打ち）と刃での斬撃を区別する設計はここが起点になる（公開された角度数値は無し）。

#### 2.5 意図的な振り vs 待機中の手の動き（anti-wiggle）
各タイトル／実装が使う手段は、単独ではなく**積み重ね**である:
1. **最低速度ゲート**（静止接触・置き当てを無効化）— 全方式共通。
2. **速度の段階化**（small/standard/big）で「小さな振りは弱い」を学習させる — Until You Fall。
3. **ガード／盾メーター制**: ガードを割るまでは何度振っても体力に届かないので、高速連打の期待値が下がる — Until You Fall、Gargantuaのコンボ点。
4. **ゲームルール側のチェック群**（武器遅延シミュレーションの代替）— Asgard's Wrath「手首waggleではタダヒットしない」。
5. **意図的な動きへの報酬（penaltyではなくreinforcement）**: 型を正しく行うと刃が覚醒・強化 — Broken Edge。
6. **疲労／スタミナ**: 空振りを疲労で制限する提案は実務ガイドでも挙がる（「full speedで振れる頻度を制限する」）。
   - 出典（index）: https://deep-matrix.com/blog/designing-vr-melee-combat/
7. **振りの「成立→終了」状態機械**: 速度が閾値を超えて立ち上がった時点で振り開始、速度低下／方向反転で終了、とするのが1振り1ヒットの土台（下記）。

※反例: Gargantuaは速度スケール＋コンボ点を入れても「精密な一撃に報酬が無い場面では waggle fest になる」と評された。**速度だけでは不十分で、「どこに・どの向きで当てるか」に報酬を付けないと最適化される**という教訓。

#### 2.6 1振り1ヒット（hit registration once per swing）
- 実務ガイドの明記: 「ルールが無いと1振りで数フレームにわたり何度も登録される。**現在の振りで既に当てた対象を記録し、繰り返しを無視する**」
  - 出典（index）: https://deep-matrix.com/blog/designing-vr-melee-combat/
- HitForge等のツール実装も同じ: 「各対象は1回の blow につき1回だけヒットし、攻撃が中断されたら striker はオフになる」
  - 出典（index）: https://www.getly.store/product/hitforge-melee-hitboxes-from-your-attack-animations-for-unity-active-frames-weap
- 一般形は (a) 振りID＋対象ごとのヒット済みセット、(b) ヒット後の短い無効ウィンドウ／クールダウン、(c) 速度が一度閾値未満に落ちる（または振り方向が反転する）まで再アームしない、の組合せ。

#### 2.7 ヒットストップ／ヒットフィードバック
- VRでは**画面全体を止める古典的ヒットストップは酔いと 1:1 追従の破壊を招くため、そのままは使いにくい**。実際に使われているのは:
  - **敵側だけの反応**: ヒット反応アニメ、active ragdoll、ノックバック、切断（部位分離）。
  - **短いスローモーション**: Blade & Sorceryのフォーカス／スローモーション、Asgard's Wrathの「斬首時のバースト的スローモーション」、GORNのパリィ後のリポスト・スローモーション。
    - 出典（index）: https://roadtovr.com/oculus-teases-asgards-wrath-combat-dismemberment/?ref=uploadvr.com
  - **ハプティクスを速度でスケール**: 「接触時に短いハプティックパルスを送り、強さを振り速度で変える。軽いタップと全力の一撃が違って感じられる」
    - 出典（index）: https://deep-matrix.com/blog/designing-vr-melee-combat/
  - **「止める」 choreography**: Until You Fallのブロックのように、プレイヤー自身の筋肉の停止で疑似力覚を作る（§1）。
  - **視覚的ハプティクス**: Saints & Sinnersの傷シェーダ（肉層の露出・デカール・頂点変形で傷の深さと角度を表現）。
- 参考（非VR一般論）: ヒットストップは通常 **30〜120ms／2〜6フレーム**、軽いヒット30〜45ms、クリティカル60〜90ms程度が目安とされる。VRで使うなら「時間停止」ではなく「敵とエフェクトだけの局所的な減速」に読み替えるのが安全。
  - 出典（index, 一般ゲームフィール解説）: https://www.launchidea.in/blog/game-development/designing-satisfying-game-feel-with-screen-shake-hitstop-and-audio

#### 2.8 衝撃速度／振り弧によるダメージスケール
- 共通形は `damage = base × f(接触点速度)` で、上限（キャップ）を付けるのが普通。下記チュートリアル実装は `damage = baseDamage × (speed / minHitVelocity)`（線形、キャップ無しの見本）。
- Until You Fall型は連続スケールに **3段階の離散フィードバック**を被せ、プレイヤーが閾値を身体で覚えられるようにしている。
- Blade & Sorcery型は速度ではなく **運動量と貫通深度**が主変数（「速さ」より「どれだけ入ったか」）。
- Gargantua型は単純な「強く振るほど大きい」＋武器の鈍り（耐久）で連打の期待値を下げる。

---

### 3. 公開された開発者トーク／ブログ／ドキュメントと「数字」

#### 3.1 数字が取れる資料（出典の格つき）

| # | 数値 | 内容 | 出典の格 |
|---|---|---|---|
| 1 | **minHitVelocity = 1.0 m/s**、**minStabVelocity = 3.0 m/s**、**stab判定: dot(速度方向, 武器forward) > 0.7**（≒45°以内）、stab倍率 2.5、damage = base × (speed / minHitVelocity) | TWD風VR近接のUnityチュートリアル実装コード（XR Interaction Toolkit）。速度はRigidbodyではなくtransform差分でサンプリング | チュートリアル実装（製品値ではない） https://nipsapp.com/how-to-make-a-vr-game-like-the-walking-dead/ |
| 2 | **fMeleeLinearVelocityThreshold = 4〜6**（推奨INI値として流通。歩行中に誤って攻撃しないためには4、コミュニティの流布値では6.0）、盾は fShieldLinearVelocityThreshold = 2.5〜4.5、盾ブロック角度 enter 20° / exit 30° | Skyrim VR の [VRInput] 設定。**単位は公式ドキュメントが無く、m/s相当と解釈されることが多いが未確認**（§Could not verify） | コミュニティ設定値 https://steamcommunity.com/app/798810/discussions/0/3288067088100079550/?ctp=1 |
| 3 | **fMeleeLinearVelocityThreshold デフォルト 200**、fMeleeAngularVelocityThreshold デフォルト 1.0、fMeleeCooldownMultiplier デフォルト 0.5 | Fallout 4 VR のINI（内部単位系。200という値は単位がm/sでないことの証拠） | コミュニティ記録 https://steamcommunity.com/app/611660/discussions/0/1635237606657842495/ |
| 4 | **strokeSpeed < 1** で早期リターン（低速移動の除外）、誤色ヒットの最低速度 **刃 15 m/s / 拳 2 m/s** | WebVRリズム剣ゲーム Moon Rider のオープンソース実装解析。15 m/sは「誤った色を切る」特殊条件の値であり、通常ヒットの閾値ではない点に注意 | オープンソース解析 https://deepwiki.com/supermedium/moonrider/4.3-collision-detection |
| 5 | 30fpsで速い一撃は **30〜65cm/フレーム** 移動。トリガー取りこぼし **62%（30fps）/ 28.1%（60fps）**、直線スイープでも **4.3%**、3点曲線スイープ **1.3%** | HitForge（Unity向け近接ヒットボックスツール）の実測 | ベンダー実測 https://www.getly.store/product/hitforge-melee-hitboxes-from-your-attack-animations-for-unity-active-frames-weap |
| 6 | ヒットストップ **30〜120ms**（軽30〜45ms／重60〜90ms） | 非VR含む一般的なゲームフィール解説の目安 | 一般解説 https://www.launchidea.in/blog/game-development/designing-satisfying-game-feel-with-screen-shake-hitstop-and-audio |
| 7 | フィードバック **3段階（small / standard / big）** | Until You Fall の速度フィードバック設計。具体的な m/s 境界値は非公開 | 開発者発言 https://vrarnews.com/details/the-pillars-of-rokar-finding-the-core-identity-of-until-you-fall-5fa2f3eff1e2f6e521f95631 |

#### 3.2 数字は無いがアルゴリズムが公開されている一次資料
- **Saints & Sinners技術ブログ（Unreal公式）** — 本調査で最も実装密度が高い。PIDハンド、慣性モーメント比例のPIDスケール、刺突の3フェーズ、質量チート。
  https://www.unrealengine.com/tech-blog/skydance-interactive-shows-how-it-injected-vr-physicality-and-melee-combat-in-the-walking-dead-saints-sinners
- **Broken Edgeインタビュー（Game Developer誌）** — PvPレイテンシ、shadow-collisions、両インスタンス平均による切断深度、one-way physics。
  https://www.gamedeveloper.com/business/honing-the-virtual-reality-swordplay-of-pvp-dueller-broken-edge
- **Until You Fall開発日誌（Schell Games / VRFocus）** — 3段階フィードバックと「怪我防止のための閾値」という設計思想。
  https://vrarnews.com/details/the-pillars-of-rokar-finding-the-core-identity-of-until-you-fall-5fa2f3eff1e2f6e521f95631
- **Blade & Sorcery U8公式ニュース** — 貫通深度ダメージ、素材別最大貫通、鎧≠HP。
  https://store.steampowered.com/news/app/629730/view/1714118468075952051
- **Unity公式CCDドキュメント** — sweepが角運動を無視すること、Speculativeのghost contact、モード別コスト。
  https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/physics-optimization/cpu/rigidbody-collision-modes
- **学術**: “Touché: Data-Driven Interactive Sword Fighting in Virtual Reality”（CHI 2020）— 手作り判定ロジックより、データ駆動の動作識別＋アニメ合成の方が現実的で魅力的な剣戟になるという評価。判定を「学習された動作分類」に置き換える選択肢の根拠。
  https://dl.acm.org/doi/abs/10.1145/3313831.3376714

#### 3.3 設計上の目安として使える「振りの実速度」
- 居合の熟練者の刀の切っ先速度は約 **17 m/s** 程度と紹介される例がある（二次的な紹介であり学術一次資料ではない）。閾値設計の感覚としては「手（柄）で 1〜3 m/s、切っ先で 5〜15 m/s」が通常の振りのレンジに入る、という程度の目安に留めるべき。
  - 出典（index, 参考程度）: https://www.instagram.com/reel/DgapgDmIhuQ/

---

### 4. 物理ベース vs アーケード式：長所・短所

| 観点 | 物理ベース（B&S / GORN / Hellsplit / Saints&Sinners） | アーケード／ルール式（Until You Fall / Asgard's / Broken Edge / Gargantua） |
|---|---|---|
| **手応え・没入感** |  emergent（創発的）。盾を押し退ける、武器を絡め取る、物を掴んで殴る等、想定外の面白さ。ただし「押し込めば刺さる」「置き当て」等の抜け道も創発する | 設計通りの手応えを再現しやすい。「止める」振り付け、指定方向コンボ、スローモーション等で疑似力覚を演出。想定外の遊びは生まれにくい |
| **力覚の欠如への対処** | 武器のたわみ（GORN）、視覚的ハプティクス＋PIDハンド（S&S）、武器遅延シミュレーション。ただし遅延は「水中で戦うようで気持ち悪い」と Asgard's が明示的に否定 | 1:1追従を絶対に崩さない（Broken Edge）代わりに、ルールと報酬で「重そうに振る」ことをプレイヤーに演じさせる |
| **anti-wiggle** | 本質的に弱い。運動量で決まるため小刻みでも刺さる／当たる抜け道が残り、対策は追加ルール（＝結局ハイブリッド化） | 本質的に強い。速度段階、方向条件、ガード制、型の一致などを自由に設計できる |
| **バランス調整** | 間接的（質量・摩擦・PID・素材パラメータ経由）。「この敵は3発で死ぬ」を保証しにくい | 直接的（HP、ガード値、倍率、クールダウン）。難易度設計が容易 |
| **パフォーマンス** | 高コスト。全オブジェクト常時シミュレーション（GORN）、active ragdoll、拘束チェーン。Quest単体では敵数・物理品質を落とす必要があった（Nomad） | 安い。数学的セグメント判定＋アニメーション反応で済み、敵数を増やせる。描画負荷に予算を回せる |
| **安定性・再現性** | ジッタ、爆発的めり込み、フレームレート依存。S&Sは質量チートまで必要だった | 決定的で再現可能。バグが「判定式」の問題として切り分けやすい |
| **マルチプレイ** | **最も不利**。B&Sは「物理＋レイテンシではパリィが成立しない」でPvPを断念。状態同期量も大きい | 有利だが容易ではない。Broken Edgeは (1) 意図的な動きへのインセンティブで速度自体を落とし、(2) shadow-collisionsで見た目を合わせ、(3) 切断深度は両者の平均、という三段構え。協力型なら Gargantua の4人Co-opのように成立例がある |
| **コンテンツ量産** | 武器は「形状と質量」を作れば挙動が付いてくる。敵の反応も物理が担う | 武器・敵ごとに反応アニメとルールの作り込みが必要 |

**結論としての推奨（依頼元プロジェクトへの当てはめ＝本レポートの統合判断）**:
現行の「数学的スイープ＋速度ゲート」は、アーケード式の判定コアとして正しい選択であり、Quest級ハードウェアと刀の高速回転を考えると、PhysXのCCD（角運動を無視する sweep、ghost contact のある Speculative）に寄せるより優位な点が多い。不足分は物理化ではなくルールで足すのが、成功タイトルの共通パターンである:
1. ゲートとダメージを **手の速度ではなく「ヒット点における刃の速度」**（＝セグメント上の最近接点の速度。前後姿勢から計算可能）で評価し、併せて **刃の移動方向と刃筋（刃の向き）の一致**を斬撃条件に加える（峰打ち／平打ちの減衰）。
2. **振りの状態機械**を入れる: 立ち上がり（速度＞閾値＆弧の累積角度が一定以上）で「振り成立」、対象ごとに1回だけヒット可、速度が下限を割る／方向反転でリセット。弧の累積（例: 30〜60°規模）は数値公開例が無いため自作プレイテストでの調整項目（§Could not verify）。
3. 突き（突き刺し）は斬撃と分離し、Saints & Sinners式に「**先端の拡大ボリューム＋表面法線方向速度**」で開始し、押し込み量でダメージを段階解放する。
4. フィードバックは時間停止ではなく、**ハプティクス強度＝速度スケール、敵側ヒット反応、斬撃音のピッチ／音量、キル時など限定場面での短いスローモーション**で構成する。
5. 数値の初期値としては、公開チュートリアル値（最低ヒット速度 1 m/s、突き 3 m/s、突き方向 dot>0.7）を「手／柄基準」の出発点にし、切っ先基準に換算して再調整するのが現実的。ただしこれらは製品タイトルの実測値ではない。

---

## Comparison Table（タイトル別一覧）

| タイトル | 方式 | ヒット判定の中核 | anti-wiggle | ダメージの主変数 | マルチ |
|---|---|---|---|---|---|
| Blade & Sorcery | 物理 | 剛体衝突＋精細ヒットボックス、貫通 | 物理そのもの（＋素材／鎧） | 運動量、**貫通深度**、素材別最大貫通 | 無し（レイテンシで断念） |
| B&S: Nomad | 物理（軽量化） | 同上、物理品質・敵数を削減 | 同上 | 同上 | 無し |
| Until You Fall | アーケード | 振り付け型。ガード→ブレイク→指定方向コンボ | ガード制＋**速度3段階フィードバック** | 振りの大きさ／速度（段階）、武器種 | 無し |
| GORN | 物理 | 全オブジェクト常時シミュレーション | 明示的対策は弱い（カオスを許容） | 物理的衝撃 | 無し |
| Hellsplit: Arena | 物理 | 物理的に正しい衝突、全身アバター | 力＋正確さ要求（切断条件） | 力、正確さ、当てた部位 | 無し |
| Swords of Gargantua | 中間 | 武器が当たると止まる表現、コンボ点 | 弱い（waggle化の指摘あり） | **振りの強さ**、コンボ点、武器の鈍り | 4人Co-op |
| TWD: Saints & Sinners | 物理＋チート | PID物理ハンド、部位・角度指定コライダ、刺突3フェーズ | PIDによる重さ（長い物ほど強い） | 物理衝撃、**刺突の押し込み深度** | 無し |
| Half-Life: Alyx | —（近接を削除） | バールを試作し削除 | — | — | 無し |
| Asgard's Wrath | ハイブリッド | 物理は「強化」であって「定義」ではない。チェック群 | 「手首waggleでタダヒット無し」、広い振り要求、武器遅延は不採用 | ルール＋物理 | 無し |
| Broken Edge | アーケード（競技） | 刃の衝突点で刃が切断、体に触れれば即死 | 意図的な動きへの報酬（Awaken）、hyper-speed無効化設計 | 衝突点の位置（柄側ほど大）、切断深度＝**両インスタンス平均** | **1v1 PvP** |

---

## Could not verify（確認できなかったこと）

- **大手タイトルの内部閾値（m/s、度、クールダウン秒）は一切公開されていない。** Until You Fallの3段階の境界値、Blade & Sorceryの貫通力の具体的パラメータ、Asgard's Wrathの「チェック群」の中身、Broken Edgeの速度上限の有無はいずれも非公開。本レポートの数値は、INI設定値・チュートリアル・オープンソース・ベンダー実測という「格の下がる出典」に限られることを明示する。
- **Skyrim VR の fMeleeLinearVelocityThreshold の単位**は公式ドキュメントが無く、「4〜6」が m/s なのか内部単位なのか確定できない（Fallout 4 VR の同名系パラメータのデフォルトが200であることから、Bethesda系は素直な m/s ではない可能性が高い）。
- **振り弧（arc）の角度閾値**（例: 何度振れば1振りと数えるか）を数値で公開した資料は見つからなかった。見つかった角度の数値は、盾ブロックの入射角（20°/30°）、突き方向の内積（>0.7 ≒ 45°以内）のみ。
- **GDC Vault の有料／会員限定トーク**（Schell Games、Sanzaru、Valve の講演本文）にはアクセスしておらず、内容は報道・開発者ブログ経由の二次情報で代替した。
- **Hellsplit: Arena の内部実装**（使用コライダ形状、速度条件）は開発者技術資料が無く、レビューと公式アップデート履歴からの推定に留まる。
- VR専用のヒットストップ時間（ms）の実測・公開値も見つからなかった（§2.7の数値は非VR一般論）。

## Sources

一次資料（開発者／公式）
- Skydance Interactive, Unreal Engine Tech Blog — Saints & Sinners の物理と近接（browser_openで全文確認）: https://www.unrealengine.com/tech-blog/skydance-interactive-shows-how-it-injected-vr-physicality-and-melee-combat-in-the-walking-dead-saints-sinners
- Trebuchet / Game Developer誌, Broken Edge インタビュー（browser_openで全文確認）: https://www.gamedeveloper.com/business/honing-the-virtual-reality-swordplay-of-pvp-dueller-broken-edge
- Schell Games (Dave Bennett), Until You Fall 開発日誌 “The Pillars of Rokar”: https://vrarnews.com/details/the-pillars-of-rokar-finding-the-core-identity-of-until-you-fall-5fa2f3eff1e2f6e521f95631
- WarpFrog, Blade & Sorcery U8 公式ニュース: https://store.steampowered.com/news/app/629730/view/1714118468075952051
- WarpFrog, Nomad FAQ（公式モッディングWiki）: https://kospy.github.io/BasSDK/Components/Guides/FAQ/AndroidFAQ.html
- Free Lives, PlayStation Blog（GORN）: https://blog.playstation.com/archive/2020/05/05/over-the-top-gladiatorial-sim-gorn-bashes-onto-ps-vr-later-this-month
- Meta Quest Blog, Blade & Sorcery: Nomad（The Baron インタビュー）: https://www.meta.com/blog/sharpen-your-sword-for-blade-and-sorcery-nomad-out-now-on-quest-2/?intern_source=blog&intern_content=releases-recap-november-1-5
- Unity公式, Collision Detection Modes / CCD: https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/physics-optimization/cpu/rigidbody-collision-modes ／ https://docs.unity.cn/2020.1/Documentation/Manual/ContinuousCollisionDetection.html ／ CapsuleCast: https://docs.unity3d.com:443/2017.1/Documentation/ScriptReference/Physics.CapsuleCast.html ／ GetPointVelocity: https://docs.unity3d.com/2022.1/Documentation/ScriptReference/Rigidbody.GetPointVelocity.html

報道・インタビュー
- GamesBeat, Blade & Sorcery / KospY インタビュー: https://gamesbeat.com/blade-sorcery-interview-one-developer-redefines-physics-for-vr-melee-combat/
- Road to VR, Asgard's Wrath（Mike Doran発言）: https://roadtovr.com/oculus-teases-asgards-wrath-combat-dismemberment/?ref=uploadvr.com
- PC Gamer, Alyx のバール削除（Robin Walker, Kotaku）: https://www.pcgamer.com/valve-cut-the-crowbar-from-half-life-alyx-in-part-because-players-kept-assuming-they-were-gordon-freeman/
- UploadVR, Alyx に Boneworks式近接が無い理由（Jason Mitchell）: https://www.uploadvr.com/half-life-alyx-boneworks-physics/
- UploadVR, Alyx 近接は「次のステップ」（Kerry Davis）: https://www.uploadvr.com/half-life-alyx-melee-combat/
- Road to VR, Until You Fall レビュー: https://roadtovr.com/until-you-fall-review-vr-hack-slash/
- UploadVR, Until You Fall レビュー（waggle防止）: https://www.uploadvr.com/until-you-fall-review/
- SSVAR, Jesse Schell 回顧（Until You Fall の「止める」設計）: https://ssvar.ch/30th-times-the-charm-jesse-schell-reflects-on-3-decades-in-vr/

レビュー・設定値・実装資料
- Wikipedia, Blade & Sorcery（物理・Nomad差分）: https://en.wikipedia.org/wiki/Blade_%26_Sorcery
- Wikipedia, Until You Fall: https://en.wikipedia.org/wiki/Until_You_Fall
- The VR Grid, Hellsplit: Arena: https://www.thevrgrid.com/hellsplit-arena/
- BabelTechReviews, Swords of Gargantua: https://babeltechreviews.com/swords-of-gargantua-vr-review/
- HitForge（Unity近接ツール、実測値）: https://www.getly.store/product/hitforge-melee-hitboxes-from-your-attack-animations-for-unity-active-frames-weap
- Rigbak, Unreal Melee Trace ドキュメント: https://www.rigbak.com/docs/soulslike-combat/melee-trace
- NipsApp, TWD風VR近接チュートリアル（閾値コード）: https://nipsapp.com/how-to-make-a-vr-game-like-the-walking-dead/
- DeepWiki, Moon Rider 衝突検出（オープンソース解析）: https://deepwiki.com/supermedium/moonrider/4.3-collision-detection
- Steam Community, Skyrim VR 推奨INI: https://steamcommunity.com/app/798810/discussions/0/3288067088100079550/?ctp=1
- Deep Matrix, Designing VR Melee Combat That Feels Good: https://deep-matrix.com/blog/designing-vr-melee-combat/
- ACM, Touché: Data-Driven Interactive Sword Fighting in VR (CHI 2020): https://dl.acm.org/doi/abs/10.1145/3313831.3376714

注記: 特記なきものは web index（browser_search）経由で 2026-12-06 に確認。Saints & Sinners 技術ブログと Broken Edge インタビューの2点は browser_open で全文を取得した。

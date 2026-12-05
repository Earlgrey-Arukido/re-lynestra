# LYNESTRA tribute 再設計（2026-12-06）
## 方針
- 継ぎはぎスクリプトをやめ、責務分離したモジュール構成にする
- 見た目（ロビー/Catacombs配置）は現行を土台に流用、システム層を書き直す
## モジュール
1. Core: GameManager（状態：Tutorial/Lobby/Dungeon）、SaveData（レベル/所持金/装備）
2. Player: 移動（CharacterController）、ステータス（HP/STA/Lv/EXP）、入力抽象化
3. Combat: 武器基底（刀/両手剣/片手剣/双剣/ナックル/魔法）、ガード/パリィ、スキルX/Y/B/A、ULT、ポーション
4. Enemy: AI状態機械（待機/追跡/予備動作/攻撃/スタン/死亡）、エリート、ドロップ
5. World: ロビー施設（SHOP/CRAFT/TRADE/QUEST/REWARDS）、ダンジョン（難易度/残機/報酬）、NPC
6. UI: HUD、メニュー、ダイアログ（オルタナ）
7. Audio: BGM切替、SE
## 順番
Core+Player → Combat → Enemy → World施設 → UI仕上げ

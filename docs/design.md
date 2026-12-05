# Re:Lynestra Open Beta 設計書 v0.1

## 1. コンセプト
- 本家 Lynestra: New Legacy（Tethered Visions、2024-10-28開発終了）の精神的後継
- VR専用アクションRPG。再現ではなく「本家超え」：VRの手触り・物理・光で上回る
- 開発者の理想形「オープンワールドMMO＋インスタンスダンジョン」を長期目標に置く
- 段階：シングル → 協力マルチ（最大4人）→ アリーナPvP

## 2. コア体験
- ロビー（集落プラザ）で準備 → ダンジョン周回 → 素材・装備 → クラフト/リフォージ → 強くなる
- 武器を替えれば戦い方が変わる（クラス固定なし、武器ロックなし）
- 刀を核に、ガード・パリィ・クラッシュ（鍔迫り合い）の読み合い

## 3. 武器・クラス
Katana / Daggers / Claymore / Gloves / Staff / Scepter / Scythe / Sword / Spear / Axe / Bow / Amulet
- 装備でモーションセットが変わる。スキルは武器ごとに4つ、4番目が特殊技
- Ultゲージはダメージで溜まる
- 刀：第2スキル Void Slash（斬り上げ＋スタン）。鞘・居合はRe版の追加要素
- 等級 F/D/C/B/A/S/SS/SSS。リフォージで等級は下がらない

## 4. ダンジョン
- Catacombs / Crystal Cavern / Ancient Ruins / Enchanted Forest / Swamp / Void系
- 難易度 Easy/Normal/Hard。Easy/Normalでは敵がclash/parry/ultimateを使わない
- Dungeon Scaling：リーダーレベル＋人数で敵がスケール
- 残機制、宝箱・破壊物・掘削、完了報酬宝箱、無限リピート
- ボス貢献度は総ダメージ5%基準

## 5. ロビー施設
DUNGEONS / CRAFT STATION / TRADE CENTER / SHOP / DAILY QUESTS / DAILY REWARDS / Settlement（資源生産）

## 6. 経済・成長
- Gold / Enchanted Shards / Heaven Stones・Shards / Battle Points / Iron Ore・Ingots / 各種Essence
- レベルキャップ60。クラフト・リフォージ・デイリークエスト・実績・プレイヤートレード
- Goldブースト上限175%、週末イベント（XP/Gold+50%＋復活回数増）

## 7. PvP
Arena：Ranked 1v1 / Casual Deathmatch / AI Practice

## 8. 技術設計
モジュール：Core / Player / Combat / Enemy / World / UI / Audio
詳細は architecture.md

## 9. ロードマップ
1. 土台：Core/Player/Combat（刀）/Enemy AI/HUD
2. ロビー＋Catacombs完全版、施設機能
3. 武器クラス追加、経済・成長
4. マルチ協力 → PvP

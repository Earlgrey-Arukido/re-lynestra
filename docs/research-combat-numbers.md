# Combat numbers from video observation (2026-12-06)

Damage numbers are combo-cumulative display (increments = per-hit).

## Hits to kill Wretched Rogue (normal attacks only)
- Claymore Lv3-4 Easy: ~94-106/hit, enemy HP 342-378, 4 hits.
- Staff Lv7-9 Easy: ~51-64/hit, enemy HP 297-439, ~6-7 hits.
- Katana Lv4 Easy: ~38-40/hit, enemy HP 420, ~11 hits (skills mixed in practice).
- Claymore Lv3 Normal: ~45-50/hit, enemy max HP ~500 (est), ~10 hits.
- Enemy HP scales with player level/party: 342-468 observed. Bosses ~1050-1104.

## Player HP
- Lv1 257.5, Lv3 267.5-277.5, Lv4 272.5-292.9, Lv5 287.5, Lv6 376 (gear), Lv9 401, Lv11 420, Lv13 440.
- Roughly 250 + 10/level + gear.

## Damage taken
- Easy: ~6-12/hit, combo cumulative up to ~40.
- Normal/high level: combo up to ~79 (2-3割 of max HP).
- HP regen over time.

## Skills confirmed
- Claymore: Berserker Rage / Unrelenting Thrust / Ground Splitter / Ult Dragon Slayer.
- Staff: Molten Pool / Hurling Glacier / Poisonous Touch / Ult Electrifying Beam.
- Ult gauge can exceed 100% (210%, 276% seen).

## Tuning applied (alpha)
- Rogue HP 350, Elite 800. Katana damage = swing speed x8, cap 90
  (typical 5m/s swing = 40 dmg, ~9 hits; strong 8m/s = 64, ~6 hits).
- Player MaxHp 250 + 10*(level-1). Enemy attack 16.

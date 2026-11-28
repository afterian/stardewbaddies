# Stardew Baddies - Design plan

Living copy (source of truth, editable with comments): https://claude.ai/artifact/Js9jk6szMgmk6fLYu1H4aP

Summary of what was agreed on 2026-11-28:

- **Goal:** harder, more interesting combat that grows with progress. Souls-like *mechanics* (read the tell, step away, punish the opening), Stardew *mood*: Relaxed by default, properly hard only from floor 100, late world bosses, or by choice.
- **Framework first:** every tough enemy is a monster plus a profile (tier, stat changes, abilities, telegraphed attacks), all data-driven.
- **Telegraphs:** wind-up, hold (danger zone on the ground), strike, recovery. A fairness rule, enforced by tests, guarantees a player can walk out of every zone at base speed (measured: 5.3 px/frame walking, 2 px/frame mid-swing, 1.2 s invincibility after a hit).
- **Elites (Diablo-like):** recoloured vanilla monsters with affixes (Volatile, Bulwark, Brutal, Swift, Molten, Frost, Vampiric, Splitter, Warded, Summoner, and more); Rare leaders with packs; champion packs; banned unfair combos.
- **Mine bosses:** one every 10 floors (10 ... 120). The floor's treasure chest stays sealed until the boss dies; the ladder stays open. Stagger meter, recovery windows, phase roars, combos and delayed strikes.
- **World bosses (Monster Hunter-like):** optional one-day fights announced by letter: Bartholomew the Unreasonably Large Moose, The Dam Foreman (deranged beaver), Old Mossfoot (Sasquatch), Captain Calamity (rogue hero), Doctor Drizzle and the Weather Engine, The Thing Beneath the Tide, The Many-Eyed Guest. Tracking clues, breakable parts, moods, relocation. Harmless to the world; removed before saving.
- **Loot:** each boss drops a trophy that crafts a weapon in the power band of its depth, with a unique effect.

Open questions are listed at the end of the living copy.

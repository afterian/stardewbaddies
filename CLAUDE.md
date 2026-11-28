# Stardew Baddies - instructions for Claude

Start every session by reading `docs/HANDOFF.md`. It links the living design plan, art list and implementation plan, which are the source of truth.

- **What:** a Stardew Valley SMAPI mod (C#, .NET 6, Stardew 1.6+) that makes combat deeper: elite affixes, telegraphed mine bosses every 10 floors, and optional open-world bosses. Souls-like mechanics, relaxed Stardew mood.
- **Decisions:** `docs/decisions.md`. Update it and `docs/HANDOFF.md` as work lands.
- **User:** first-time modder. Claude writes and tests the code; give the user short, exact steps for anything they must do on the PC or Steam Decks.
- **Code split:** game-independent rules in `src/StardewBaddies.Core` (no game references; a test enforces it). Boss data in `src/StardewBaddies/assets/bosses/*.json`. Every attack must pass `FairnessRule` (tests check all boss files at every difficulty).
- **Bosses:** tagged vanilla monsters, never custom monster classes (multiplayer sync and saves). Host runs AI; state goes through `modData`.
- **Testing:** `dotnet test tests/StardewBaddies.Tests`. The mod can be compiled without the game using the DLLs in `E:\Projects\stardewenergistics\.refs\game` (`-p:GamePath=... -p:EnableModDeploy=false`). In-game checks on the PC; debug commands are listed in the handoff.
- **Deploy:** the mod pack loader lives in afterian/stardewmodmaster (`deploy/mods.json`). Don't add this mod there without the user's go-ahead.
- **Art:** placeholders until PNGs appear in `artwork/exports/`; the build copies them to `assets/sprites/`.
- **Originals only:** no names, art or designs copied from other games.

# Stardew Baddies

A Stardew Valley SMAPI mod by afterian that makes combat deeper: elite monsters with affixes, telegraphed mine bosses every 10 floors, and optional open-world bosses. Souls-like mechanics, relaxed Stardew mood.

- [Handoff](docs/HANDOFF.md): status, decisions, next steps. **Start here.**
- [Design plan](docs/design-plan.md): the design, once agreed.
- [Decisions](docs/decisions.md): confirmed choices and open questions.
- [Art asset list](docs/art-asset-list.md) and [implementation plan](docs/implementation-plan.md).

## Layout

- `src/StardewBaddies/`: the SMAPI mod (`manifest.json`, `ModEntry.cs`, `ModConfig.cs`, `i18n/`).
- `src/StardewBaddies.Core/`: game-independent logic, tested without the game.
- `tests/StardewBaddies.Tests/`: xUnit tests (`dotnet test tests/StardewBaddies.Tests`).
- `artwork/exports/`: final PNGs; each one is copied into the built mod.

## Build on the PC

Needs Stardew Valley 1.6+, SMAPI 4.5.2+ and the .NET 8 SDK (same as the other mods).

```
dotnet build src/StardewBaddies/StardewBaddies.csproj
```

ModBuildConfig copies the built mod into the game's `Mods` folder. Start the game through SMAPI and type `baddies` in the SMAPI console to check it loaded. `baddies_floor10` takes you straight to the first boss.

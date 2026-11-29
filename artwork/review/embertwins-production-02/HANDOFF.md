# Floor 90 | The Ember Twins art handoff

The Ember Twins are a two-body encounter. Keep Fen's vermilion scowl, tapering limbs and jagged crown distinct from Pip's short golden, round silhouette and hooked crest. Native art aims for roughly 35 px and 23 px respectively versus the approximately 27 px opaque neutral farmer reference. Use one scale per twin and action group, and compare both at the same 4x northeast camera zoom before adopting. The hitboxes and shared fight state are unchanged.

New concept-referenced full-body cels are registered into separate Fen/Pip strips. Side strips face right and are mirrored by the renderer. Each Mirror Dash, Fire Cross and Swap action preserves its 3-frame windup, 2-frame hold and 3-frame strike contract; timing remains in the existing art map. Dash, cross-tile flame, smoke puff and tether stay separate from bodies. Tether has matching tile-edge connectors. Loot retains inventory dimensions and 20x80 hat stack (down, right, left, up).

To evaluate, use the staged replacement textures together with its matching 56x48 cell art map. Do not swap textures alone under the old dimension contract. Update the mine art builder’s manifest selection before adopting. Verify mirrored moves, actor handoff, swap puff, floor fire reads, tether direction, grounded and airborne feet, and matching draw depth in a disposable save. No active assets, hitboxes, game code, Mods install or publishing were changed.


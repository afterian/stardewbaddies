# Floor 30: Sir Rustvow redraw

Follow-up to [the mine boss redraw workflow](mine-boss-redraw-workflow.md). Rustvow uses the approved design: oversized slotted visor, cream moth, oxidized steel, bronze-rimmed shield and a chipped blade.

- New full-body drawings for locomotion, sleep/wake, recoil, stagger, roar, defeat, cleave, shield shove and three-hit combo. The moth, arcs, sparks and rewards are redrawn separately. The old sprites are not source parts.
- Eight indexed source boards and the packer are kept under `artwork/review/rustvow-production-02`. Remove the cyan key, retain a single draw scale within each pose group, correct source aspect, align boots to the shared ground line, and preserve clean margins for the blade. Check the larger boss sprite against the farmer at 4×, not by looking at the canvas size.
- Body frames are 64×56 with ground anchor (32,53), at unchanged 4× draw scale. Original attack beat names, durations, frame counts and combo slice starts are retained. Both combo strike strips have 9 frames, ordered 3 per swing. The smaller effects and gear keep their original frame dimensions and facing order.
- For a local art test use the staged textures together with the staged `src/StardewBaddies/assets/art/rustvow.json`. Do not replace just the PNGs: the former build expects 32×32. Before adopting the art, update the mine art builder's Rustvow manifest selection, not only the generated art map.
- Check boots, blade pivot, visor expression, shared scale and the three distinct hits in a disposable Floor 30 save. Hitboxes, timings and active game files are untouched. No install or publish.


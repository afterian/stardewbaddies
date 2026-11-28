# Bartholomew animation pack, V02

Source of truth: the complete Batch 2 list in docs/art-asset-list.md for filenames, counts, sizes, and action beats. Approved character sheet artwork/concepts/bartholomew/bartholomew-dragon-threat-design-v01.png for likeness. The separate bird nest is the one new silhouette element, per the updated brief.

- 68 exact Batch 2 PNGs in artwork/exports: 42 body strips (front, required side copies and side-only relocation), six modular part strips, four angry-bird strips, eight effects, three clues and five items/mail assets. 249 cels.
- Body strips: 96 x 64 at 1x, no built-in antlers or nest, fixed bottom-center foot anchor (48,63). Each cel carries [x,y,pose] for the poll attachment, supported pose indices 0 level, 1 lowered, 2 raised, 3 tilted back. Individual parts can be swapped for their corresponding broken state. Side faces right and can be mirrored; use actual body width and invert offsets when mirroring the complete composition.
- Attachment local roots: left antler (38,30), right antler (10,30), nest (16,20). Start with local top-left = body head position minus part root. Reviewed front offsets: antlers (0,0), nest (-13,-10). Right-facing art offsets: left (-4,-3), right (-7,+1), nest (-18,-10). In preview, antlers behind the body polish and nest above. Part drawing should not crop to the body cel. Use the manifest for accurate sockets/timings.
- Charge/windup, hold, run, skid/stuck; belly-flop windup, tuck/air, land, roll-up; bellow inhale, hold, strike. Code owns root movement, flight height, zone shapes and windows. Event cels are proposed cosmetics, not a gameplay or damage change. Hold loops can be stretched by runtime.
- v01 retired locally: prior exact-match exports are kept in artwork/review/bartholomew-production-02/v01-export-backup and the earlier production-01 ZIP/review. No other art export was changed.

Editable pipeline: artwork/source/assemble_bartholomew_02.py and the source art/part, FX, and item scripts inside artwork/review/bartholomew-production-02. The review ZIP also includes these sources, detailed manifests, and the body-space art inputs.
Validated every filename, strip geometry, nonempty cel and binary alpha against the updated list. Art review only: no game wiring, installation, or playtest in this delivery.

# Parallel mine boss redraw queue

This is the art candidate queue. See [mine boss redraw workflow](mine-boss-redraw-workflow.md) for the process. The current request authorizes full candidate production in parallel, with a new artist for each boss. Do not replace, install, or publish active assets before review. Floor 10 Mudmaw is not included; the owner said it turned out fine. Floors 20 and 30 were already redrawn and are staged.

- Wave 1: 40 Rimeback; 50 Glasswing Matriarch; 60 Frozen Choir; 70 Old Grindstone; 80 Cindershell; 90 Ember Twins.
- Wave 2: 100 Magma Wyrmling; 110 Obsidian Warden; 120 Deep Heart.
- Special QA: Glasswing shield silhouette and closed/open posture; Choir three pitch identities; Ember Twins two identities and lead ordering; Deep Heart paired echo art and timeline. Keep any distinct existing engineering bug documented, not silently changed in the art pass.
- Review scope: fresh whole-body drawings at boss scale, native sprite integrity, before/after readable motion and a matching runtime art map. Dimensions and anchor can change deliberately; combat timing, game data and hitboxes must not silently change. Keep art staged at `artwork/review/<boss>-redraw-v02`. Each candidate should list remaining old assets or known gaps explicitly.


## Delivered for review

All nine redraw candidates for Floors 40 through 120 are staged on E:. The matching PNGs and art maps are grouped in artwork/review/mine-boss-redraw-delivery/StardewBaddies-Mine-Redraw-Floors40-120.zip. The per-boss folders retain source boards, motion previews and detailed handoffs. The original assets, game code, combat timings and hitboxes were not replaced or playtested. Deep Heart's pre-existing paired-echo timing/art routing remains a separate engineering issue; its references to existing effects stay intact.


## Adopted

All nine were imported into the game on 2026-11-29 as `artwork/review/<boss>-production-02` with `tools/import_boss_art.py`, together with Rootmother and Sir Rustvow. The Deep Heart's paired echoes now show the second boss's echo for the second attack (it was a builder bug). Cindershell's stagger plays all four frames.

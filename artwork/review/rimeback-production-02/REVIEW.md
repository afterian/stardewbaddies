# Floor 40 | Rimeback redraw review candidate

Freshly posed full-body pixel frames from the approved bear concept. Same expressive rosy face, blue back ridge and big paws; new padded trot, two-paw stomp, low belly slide, loaded shake, sneeze and roll. Front and right-facing strips are independently generated; the game supplies any mirroring permitted by its existing playback mapping.

The main body retains game draw scale 4, with a larger 72 x 56 source cell anchored at (36,53). Move and attack timing, effect anchors, clips, and actual combat collision are unchanged. Effects and item frames keep their old source dimensions. Inspect candidate configuration with candidate textures, never mix old geometry with new sheets. Stage only; no mod installation, active build changes, or in-game verification.

Local reconstruction: intake holds keyed, palette-indexed source boards, masters the reconstructed PNG boards. Native frame assembly, timing validation and preview generation are in pack_rimeback.py. Do not use the existing old-manifest generator as-is to adopt the candidate or it will assume the old body cell. The matching isolated JSON accompanies the assets in runtime-preview.

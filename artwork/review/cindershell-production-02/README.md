# Floor 80 Cindershell rebuild
Candidate only; active runtime and art stay unchanged. Approved basis: boss-roster-01/mine-fire/cindershell.png.

- Fixed identity: immense dusty basalt plates with glowing magma seams, fractured sandstone skirt, rusty mottle, squared claws and a heavy ochre beak, with a single vent. The front face still reads as stern and weathered, not a dragon.
- All body poses drawn fresh from the approved sheet. Locomotion loads weight onto opposite stone feet, windups exaggerate low compression, spin tucks and changes shell orientation, and the vent recoils on the volley. Detached projectile and floor effects remain separate assets.
- Native body target 48 x ~32 art inside 64 x 56; idle target stays a large, low silhouette compared to the 27-pixel farmer. Foot contact y=53 and horizontal anchor x=32 at game scale 4. Body timing, attacks, links and effect sheet dimensions come from the active art map. Runtime requests four stagger frames where the original strip had three; this candidate restores missing fourth frame and uses the original runtime timing.
- Masters are PNGs keyed to the native color palette; RLE intake files preserve white/black/ember hues, geometry remains untrimmed in the strips. This is an ImageGen redraw, not a transform of the old game sprites.
- Review 4x with Cindershell-Floor80-Redraw.gif and Cindershell-Scale-Check.png. Check transitions against the separate effects during a disposable Floor 80 playtest before adopting. The isolated candidate includes matching art map and a production manifest with SHA-256.

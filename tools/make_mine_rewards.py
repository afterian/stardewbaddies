"""Writes the mine boss reward files src/StardewBaddies/assets/rewards/<boss>.json for floors 20-120:
trophy, weapon (with its Effect, see Patches/WeaponPatches.cs), boots, hat and wall trophy.

    python tools/make_mine_rewards.py
"""
import json, os, struct
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT=ROOT+'/src/StardewBaddies/assets/rewards'
def size(sprite):
    with open(f'{ROOT}/artwork/exports/{sprite}.png','rb') as f: h=f.read(24)
    w,hh=struct.unpack('>II',h[16:24]); return w//16, hh//16
def letter(trophy_name, intro):
    return f"@,^{intro}^^You learned:^{{{{recipes}}}}^Craft them at any crafting menu.^^   -Marlon[#]{trophy_name}"
R=[
 dict(boss='Rootmother',floor=20,trophy=('RootmotherCrown',"Rootmother's Crown",350,'trophy-rootmother',"A ring of tiny glowing mushrooms on a root band. She was very proud of it."),
  intro="Rootmother finally curled up for a nap. That mushroom crown of hers is good for more than looking smug.",
  weapon=('RootsnareWhipSword','Rootsnare Whip-Sword',800,'weapon-rootsnare-whip-sword',"A slim sword whose blade is a twisted root, with a mushroom on the pommel. Hits sometimes root a monster in place for a moment.",3,14,26,0,1.0,0.02,3,'root-snare',{'334':4,'92':10,'EliteEssence':2}),
  boots=('RootwalkerBoots','Rootwalker Boots',400,'boots-rootwalker-boots',"Bark boots with little roots for laces. They grip the cave floor.",2,2,1,{'388':30,'92':5}),
  hat=('MushroomCrown','Mushroom Crown',200,'hat-mushroom-crown',"A crown of three glowing cave mushrooms. Fit for a beetle queen.",{'420':2}),
  wall=('MountedRootmother','Mounted Rootmother',600,'wall-trophy-rootmother',"Her shell on a plaque, crown on top, roots curling round the edges.",{'388':20,'92':5})),
 dict(boss='Rustvow',floor=30,trophy=('RustvowOath',"Rustvow's Broken Oath",450,'trophy-rustvow',"A cracked wax seal on a rusty ribbon. He meant every word of it."),
  intro="Sir Rustvow has finally gone off duty. I found his broken oath in the scrap, and his old blacksmith's notes with it.",
  weapon=('OathkeeperBlade','Oathkeeper Blade',1000,'weapon-oathkeeper-blade',"A straight knightly sword, rust on the edge and gold on the hilt. Every third hit in a row does double damage.",3,16,30,0,1.0,0.03,3,'third-hit',{'335':3,'334':2,'EliteEssence':2}),
  boots=('ClankingSabatons','Clanking Sabatons',500,'boots-clanking-sabatons',"Rusty armoured boots with pointy toes. Everyone hears you coming.",3,1,6,{'335':2,'380':10}),
  hat=('TooBigHelm','Too-Big Helm',250,'hat-too-big-helm',"Sir Rustvow's helmet, a little too big. The moth still lives in the visor.",{'380':5}),
  wall=('MountedRustvow','Mounted Rustvow',700,'wall-trophy-rustvow',"His helmet on a plaque with a crossed sword behind it. The moth sits on top.",{'388':20,'335':1})),
 dict(boss='Rimeback',floor=40,trophy=('RimebackIcicle','Rimeback Icicle',600,'trophy-rimeback',"An icicle that never melts, from Rimeback's back. It's cold enough to sting."),
  intro="Rimeback has gone back to sleep for the winter, or for good. Its icicles don't melt, and that's useful.",
  weapon=('RimefangDagger','Rimefang Dagger',1400,'weapon-rimefang-dagger',"A dagger carved from a never-melting icicle. Every fifth hit freezes a monster for a moment.",1,22,38,0,0.5,0.04,3,'fifth-freeze',{'335':3,'84':2,'EliteEssence':3}),
  boots=('SnowpawBoots','Snowpaw Boots',700,'boots-snowpaw-boots',"Fluffy boots with paw-print soles. Warm, and very quiet.",3,2,3,{'84':1,'440':5}),
  hat=('RimebackEarmuffHood','Rimeback Earmuff Hood',300,'hat-rimeback-earmuff-hood',"A shaggy hood with round earmuffs and rosy felt cheeks.",{'440':5}),
  wall=('MountedRimeback','Mounted Rimeback',900,'wall-trophy-rimeback',"Rimeback's grumpy face on a plaque, icicles and all.",{'388':20,'84':1})),
 dict(boss='Glasswing',floor=50,trophy=('GlasswingScale','Glasswing Scale',750,'trophy-glasswing',"A scale of frosted glass from the Matriarch's wing. It sparkles in any light."),
  intro="The Glasswing Matriarch has flown her last lap. Her wing scales are as tough as they are pretty.",
  weapon=('FrostwingRapier','Frostwing Rapier',1700,'weapon-frostwing-rapier',"A thin blade with a frosted-glass guard. Critical hits throw out a small cone of frost.",0,26,42,0,0.8,0.06,3,'crit-frost',{'336':2,'335':2,'EliteEssence':3}),
  boots=('GlasswingSlippers','Glasswing Slippers',850,'boots-glasswing-slippers',"Pale slippers with little glass wings at the heels.",3,3,2,{'338':3,'767':5}),
  hat=('MothAntennaeHeadband','Moth Antennae Headband',300,'hat-moth-antennae-headband',"Fluffy antennae on a headband. You'll want to fly toward lamps.",{'767':5}),
  wall=('MountedGlasswing','Mounted Glasswing',1100,'wall-trophy-glasswing',"Her glassy wings spread out on a long plaque.",{'388':25,'338':2})),
 dict(boss='Choir',floor=60,trophy=('ChoirCandle','Choir Candle',850,'trophy-choir',"A candle that relights itself and hums, slightly off-key."),
  intro="The Frozen Choir has sung its last note. One of their candles keeps relighting itself; I've found a use for it.",
  weapon=('HymnalHalberd','Hymnal Halberd',2000,'weapon-hymnal-halberd',"A long blade that rings like a bell. Every fourth hit sends out a ring of sound that pushes monsters back.",3,30,46,-1,1.2,0.03,3,'sound-ring',{'336':3,'768':3,'EliteEssence':3}),
  boots=('ChoirstepBoots','Choirstep Boots',950,'boots-choirstep-boots',"Soft robed boots. Your steps hum along with you.",4,2,4,{'768':2,'440':5}),
  hat=('CandleCrown','Candle Crown',350,'hat-candle-crown',"A ring of three small candles. They never drip.",{'768':1}),
  wall=('MountedChoir','Mounted Choir',1200,'wall-trophy-choir',"All three ghosts on one plaque, mouths open mid-note.",{'388':25,'768':2})),
 dict(boss='Grindstone',floor=70,trophy=('GrindstoneHeart','Grindstone Heart',1000,'trophy-grindstone',"A warm round stone that beats very, very slowly."),
  intro="Old Grindstone has finally sat down for good. His heart is still warm, and it's the toughest stone I've seen.",
  weapon=('MillstoneMaul','Millstone Maul',2300,'weapon-millstone-maul',"A small millstone on a thick handle. Hits on a stunned or staggered monster do half again as much damage.",2,34,52,-2,1.5,0.02,3,'stagger-crush',{'336':3,'390':50,'EliteEssence':3}),
  boots=('GravelTreads','Gravel Treads',1050,'boots-gravel-treads',"Heavy stone-soled boots with moss on the toes.",4,3,5,{'390':40,'336':1}),
  hat=('MossyBrowCap','Mossy Brow Cap',350,'hat-mossy-brow-cap',"A stone cap with two big mossy eyebrows. Looks grumpy on anyone.",{'390':20}),
  wall=('MountedGrindstone','Mounted Grindstone',1300,'wall-trophy-grindstone',"Grindstone's grumpy face on a plaque, eyebrows and all.",{'390':40,'388':20})),
 dict(boss='Cindershell',floor=80,trophy=('CindershellPlate','Cindershell Plate',1200,'trophy-cindershell',"A plate of shell that glows orange in the cracks. Never quite cools down."),
  intro="Cindershell has finally gone to sleep. A piece of its shell is still glowing on my desk.",
  weapon=('CinderguardSword','Cinderguard Sword',2700,'weapon-cinderguard-sword',"A broad sword with a shell-plate guard. Blocking with its special move sends fireballs back.",3,40,56,0,1.0,0.03,3,'block-reflect',{'336':4,'82':2,'EliteEssence':4}),
  boots=('CinderstepBoots','Cinderstep Boots',1200,'boots-cinderstep-boots',"Charcoal boots with glowing seams. Toasty.",5,2,7,{'82':1,'382':10}),
  hat=('LittleVolcanoHat','Little Volcano Hat',400,'hat-little-volcano-hat',"A tiny volcano that puffs a little smoke now and then.",{'382':10}),
  wall=('MountedCindershell','Mounted Cindershell',1500,'wall-trophy-cindershell',"Cindershell's sleepy face on a plaque, volcano and all.",{'388':25,'82':1})),
 dict(boss='EmberTwins',floor=90,trophy=('TwinEmbers','Twin Embers',1400,'trophy-embertwins',"Two little flames that keep bickering in your pocket."),
  intro="The Ember Twins have stopped bickering at last. Their embers still argue in the jar I keep them in.",
  weapon=('TwinflameDaggers','Twinflame Daggers',3000,'weapon-twinflame-daggers',"A pair of curved daggers, one red and one yellow. Every second hit adds a little burst of flame.",1,44,60,1,0.5,0.05,3,'twin-burst',{'336':3,'337':1,'EliteEssence':4}),
  boots=('TwinstepBoots','Twinstep Boots',1350,'boots-twinstep-boots',"One red boot, one yellow boot. They match perfectly.",4,4,2,{'82':1,'64':1}),
  hat=('ImpHorns','Imp Horns',400,'hat-imp-horns',"Two little flame-tipped horns on a band. Mischief not included.",{'82':1}),
  wall=('MountedEmberTwins','Mounted Ember Twins',1700,'wall-trophy-embertwins',"Fen and Pip side by side on a plaque, still pulling faces.",{'388':25,'82':2})),
 dict(boss='Wyrmling',floor=100,trophy=('WyrmlingHorn','Wyrmling Horn',1600,'trophy-wyrmling',"One of the wyrmling's oversized horns. It's warm, and far too big for its head."),
  intro="The Magma Wyrmling has flown off, or something like it. It left a horn behind, and I know just what to do with it.",
  weapon=('WyrmfangGlaive','Wyrmfang Glaive',3400,'weapon-wyrmfang-glaive',"A curved blade on a long haft, edged with a fang. Its special move breathes a short cone of fire.",3,50,66,-1,1.1,0.04,3,'special-breath',{'337':2,'848':10,'EliteEssence':5}),
  boots=('DrakescaleBoots','Drakescale Boots',1500,'boots-drakescale-boots',"Red and gold scale boots. Warm all winter.",5,3,7,{'848':5,'336':1}),
  hat=('WyrmlingHorns','Wyrmling Horns',450,'hat-wyrmling-horns',"A pair of horns slightly too big for anyone.",{'848':3}),
  wall=('MountedWyrmling','Mounted Wyrmling',1900,'wall-trophy-wyrmling',"The wyrmling's head on a plaque, horns first.",{'388':30,'848':3})),
 dict(boss='Warden',floor=110,trophy=('WardensEye',"Warden's Eye",1800,'trophy-warden',"The Warden's single glowing eye. It still keeps watch."),
  intro="The Obsidian Warden has finally stood down. Its eye still glows; I'd keep it facing a wall.",
  weapon=('ObsidianWatchblade','Obsidian Watchblade',3800,'weapon-obsidian-watchblade',"A glossy black blade with a violet eye in the guard. Hits mark a monster; marked monsters take more damage for a few seconds.",3,54,70,0,1.0,0.04,3,'violet-mark',{'337':3,'575':1,'EliteEssence':5}),
  boots=('ObsidianGreaves','Obsidian Greaves',1700,'boots-obsidian-greaves',"Black glassy greaves with a violet shine.",6,3,6,{'575':1,'337':1}),
  hat=('SentinelVisor','Sentinel Visor',500,'hat-sentinel-visor',"A narrow obsidian visor with one glowing slit.",{'575':1}),
  wall=('MountedWarden','Mounted Warden',2100,'wall-trophy-warden',"The Warden's head on a long plaque, eye still glowing.",{'388':30,'575':1})),
 dict(boss='DeepHeart',floor=120,trophy=('DeepHeartShard','Deep Heart Shard',2500,'trophy-deepheart',"A shard of the mines' heart. It flickers through the colours of every boss you've beaten."),
  intro="You've calmed the Deep Heart. The mines feel quieter today. This shard remembers every boss you beat down there.",
  weapon=('HeartrootBlade','Heartroot Blade',4500,'weapon-heartroot-blade',"A crystal blade wrapped in roots. Each hit borrows the colour and a small trick of an earlier boss.",3,58,74,0,1.0,0.05,3,'heart-echo',{'337':5,'74':1,'EliteEssence':6}),
  boots=('HeartrootBoots','Heartroot Boots',2000,'boots-heartroot-boots',"Root-laced boots with crystal toes. They glow in the dark.",6,4,6,{'337':2,'72':1}),
  hat=('CrystalCirclet','Crystal Circlet',600,'hat-crystal-circlet',"A thin circlet with a crystal that shifts colour.",{'72':1}),
  wall=('MountedDeepHeart','Mounted Deep Heart',2500,'wall-trophy-deepheart',"The Deep Heart in its root cage, mounted on a plaque. It still pulses, gently.",{'388':30,'337':2})),
]
for r in R:
    tk,tn,tp,ts,td=r['trophy']
    items=[{'Key':tk,'Kind':'Object','Name':tn,'Price':tp,'Description':td,'Sprite':ts}]
    k,n,p,s,d,wt,mn,mx,sp,kb,cc,cm,eff,rec=r['weapon']
    items.append({'Key':k,'Kind':'Weapon','Name':n,'Price':p,'Description':d,'Sprite':s,'WeaponType':wt,'MinDamage':mn,'MaxDamage':mx,'Speed':sp,
                  'Knockback':kb,'CritChance':cc,'CritMultiplier':cm,'Effect':eff,'Recipe':{tk:1,**rec}})
    k,n,p,s,d,de,im,col,rec=r['boots']
    items.append({'Key':k,'Kind':'Boots','Name':n,'Price':p,'Description':d,'Sprite':s,'Defense':de,'Immunity':im,'BootsColor':col,'Recipe':{tk:1,**rec}})
    k,n,p,s,d,rec=r['hat']
    items.append({'Key':k,'Kind':'Hat','Name':n,'Price':p,'Description':d,'Sprite':s,'Recipe':{tk:1,**rec}})
    k,n,p,s,d,rec=r['wall']
    w,h=size(s)
    items.append({'Key':k,'Kind':'Furniture','Name':n,'Price':p,'Description':d,'Sprite':s,'Width':w,'Height':h,'Recipe':{tk:1,**rec}})
    data={'Boss':r['boss'],'Letter':letter(tn,r['intro']),'Items':items}
    band='10-30: Cutlass / Iron Edge tier' if r['floor']<=30 else '40-70: Claymore / Tempered Broadsword tier' if r['floor']<=70 else '80-120: Obsidian Edge / Lava Katana tier'
    txt=f"// {r['boss']}'s rewards (floor {r['floor']}). Recipes unlock on the first kill; Marlon's letter arrives the next morning.\n// Weapon band (design plan): bosses {band}.\n"+json.dumps(data,indent=2)+'\n'
    open(f"{OUT}/{r['boss'].lower()}.json",'w').write(txt)
print('ok')

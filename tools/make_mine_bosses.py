"""Writes the mine boss fight files src/StardewBaddies/assets/bosses/<boss>.json for floors 20-120.

The numbers live here so the roster stays consistent (health and damage climb with the floor). Every attack still has
to pass FairnessRule: run `dotnet test tests/StardewBaddies.Tests` after changing anything.

    python tools/make_mine_bosses.py
"""
import json, os
OUT=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'src','StardewBaddies','assets','bosses')
E='(O)afterian.StardewBaddies_'
def atk(id, w, h, s, r, zone, dmg, track=0, **kw):
    a={'Id':id,'WindupMs':w}
    if track: a['TrackMs']=track
    a.update({'HoldMs':h,'StrikeMs':s,'RecoveryMs':r,'Zone':zone,'Damage':dmg})
    a.update(kw); return a
def roar(adds=0, pace=0.85, msg='', radius=2, at=0.5):
    return {'AtHealth':at,'Adds':adds,'PaceScale':pace,**({'Message':msg} if msg else {}),
            'Roar':{'Id':'phase-roar','WindupMs':300,'HoldMs':1200,'StrikeMs':0,'RecoveryMs':500,'Zone':{'Shape':'Circle','Radius':radius,'OnSelf':True},'Damage':0}}
def drops(trophy, extra):
    return [{'ItemId':E+trophy,'Min':1,'Max':1,'Chance':1},{'ItemId':E+'EliteEssence','Min':1,'Max':3,'Chance':1}]+[
        {'ItemId':f'(O){i}','Min':a,'Max':b,'Chance':c} for i,a,b,c in extra]
def boss(id,name,floor,hp,contact,speed,poise,big,comment,attacks,phases,dr,**kw):
    d={'Id':id,'Name':name,'MineLevel':floor,'Health':hp,'ContactDamage':contact,'MoveSpeed':speed,'WakeRangeTiles':6,'WakeMs':1200,
       'GapMs':kw.pop('gap',1000),'Poise':poise,'StaggerMs':2500,'StaggerDamageTaken':1.5,'Scale':1.75,'Tint':kw.pop('tint','200,200,200')}
    if big: d.update({'HitWidth':2.5,'HitHeight':1.8})
    else: d.update({'HitWidth':1.5,'HitHeight':1.2})
    d.update(kw); d['Attacks']=attacks; d['Phases']=phases; d['Drops']=dr
    txt='// '+'\n// '.join(comment)+'\n'+json.dumps(d,indent=2)+'\n'
    open(os.path.join(OUT,id.lower()+'.json'),'w').write(txt)

C=lambda **k: {'Shape':'Circle',**k}
boss('Rootmother',"Rootmother, the Beetle Queen",20,1500,7,1.6,12,False,
 ["Rootmother, the floor 20 boss. Normal values; Relaxed (default) and Souls scale them. Times in ms, distances in tiles.",
  "Teaches: watch the ground move (burrow), step off the line (acid). Phase 2 at 50%: three beetle grubs."],
 [atk('burrow',600,1100,250,1600,C(Radius=1,Tracks=True,Pinned=True),22,track=1300,Knockback=8,MinRange=2,Weight=2,RecoveryDamageTaken=1.3),
  atk('acid-line',500,900,300,1100,{'Shape':'Line','Length':7,'Width':1,'Offset':1,'OnSelf':True},14,MaxRange=9,Weight=2)],
 [roar(adds=3,msg='{0} rears up and calls her grubs!')],
 drops('RootmotherCrown',[(684,4,8,1),(420,1,3,0.5)]),tint='120,90,50')

boss('Rustvow',"Sir Rustvow, the Empty Armour",30,1900,8,1.5,14,False,
 ["Sir Rustvow, the floor 30 boss. Teaches: get out of the cone (cleave, a full second's hold), step aside (shield shove),",
  "and from 50% count to three (three marked swings with a gap after each, longer than the hit invincibility)."],
 [atk('cleave',600,1000,250,1500,{'Shape':'Cone','Length':3,'Width':5,'Offset':1,'OnSelf':True},26,MaxRange=4,Weight=3),
  atk('shield-shove',500,900,400,1300,{'Shape':'Line','Length':5,'Width':1,'OnSelf':True},18,Knockback=12,Dash=True,MinRange=2,Weight=2),
  atk('combo-1',500,700,200,450,{'Shape':'Arc','Radius':2,'OnSelf':True},14,FromPhase=1,FollowUp='combo-2',MaxRange=4,Weight=3,RecoveryDamageTaken=1),
  atk('combo-2',300,900,200,450,{'Shape':'Arc','Radius':2,'OnSelf':True},14,FollowUpOnly=True,FollowUp='combo-3',RecoveryDamageTaken=1),
  atk('combo-3',300,900,250,1700,{'Shape':'Line','Length':3,'Width':3,'Offset':1,'OnSelf':True},18,FollowUpOnly=True,RecoveryDamageTaken=1.5)],
 [roar(adds=1,msg='{0} raises his sword. His moth is cross!')],
 drops('RustvowOath',[(380,5,10,1),(335,1,2,0.5)]),tint='170,90,50')

boss('Rimeback',"Rimeback, the Frost Badger",40,2400,9,1.7,15,False,
 ["Rimeback, the floor 40 boss. Teaches: stand in the middle (ice ring), step off the lane (belly slide),",
  "watch the falling shards (back shake). It doesn't hurt to touch while it stamps out the ring."],
 [atk('ice-ring',600,1100,250,1400,{'Shape':'Ring','Radius':4,'InnerRadius':2,'OnSelf':True},28,MaxRange=5,Weight=2),
  atk('belly-slide',600,1000,450,1600,{'Shape':'Line','Length':7,'Width':1,'OnSelf':True},24,Knockback=10,Dash=True,MinRange=3,Weight=2),
  atk('back-shake',600,1000,250,1200,C(Radius=0,Count=5,Spread=3),16,Weight=2)],
 [roar(msg='{0} sneezes, and gets cross about it!')],
 drops('RimebackIcicle',[(84,1,2,1),(80,1,3,0.6)]),tint='200,220,240')

boss('Glasswing',"The Glasswing Matriarch",50,2900,10,1.8,16,True,
 ["The Glasswing Matriarch, the floor 50 boss. Teaches: leave the cross (she dives into its centre), don't stand in front of her",
  "(frost dust, slows), and wait for it (wing shield: hits glance off until the wings open, then she's dizzy)."],
 [atk('dive-cross',700,1100,300,1800,{'Shape':'Cross','Length':4,'Width':1,'Tracks':True,'Pinned':True},30,track=1300,MinRange=2,Weight=2,RecoveryDamageTaken=1.3),
  atk('dust-cone',600,1000,350,1300,{'Shape':'Cone','Length':5,'Width':5,'Offset':1,'OnSelf':True},22,SlowMs=1500,MaxRange=6,Weight=2),
  atk('wing-shield',400,2500,300,2000,C(Radius=1,OnSelf=True),0,Shielded=True,Knockback=10,Weight=1,RecoveryDamageTaken=1.5)],
 [roar(adds=3,msg='{0} flares her wings. Mothlings!')],
 drops('GlasswingScale',[(767,4,8,1),(66,1,2,0.5)]),tint='230,220,250')

boss('Choir',"The Frozen Choir",60,3400,10,1.6,16,False,
 ["The Frozen Choir, the floor 60 boss: three ghosts (low, mid, high) side by side, one health bar.",
  "Teaches: watch who's singing (solo note rings round one ghost), don't stand in the row between them (harmony beam),",
  "step off the lane (the high ghost swoops, the others follow)."],
 [atk('solo-note',500,1000,300,1100,C(Radius=2,OnSelf=True),24,Lead='random',Weight=3),
  atk('harmony-beam',600,1000,400,1300,{'Shape':'Bar','Length':6,'Width':1,'OnSelf':True},30,Weight=2),
  atk('solo-swoop',500,900,450,1300,{'Shape':'Line','Length':6,'Width':1,'OnSelf':True},20,Lead='high',Dash=True,MinRange=3,Weight=2)],
 [roar(msg='{0} hits one big note together!')],
 drops('ChoirCandle',[(768,2,5,1),(62,1,2,0.5)]),tint='150,200,230',
 HitWidth=5.5, Members=[{'Id':'low','Offset':-2},{'Id':'mid','Offset':0},{'Id':'high','Offset':2}])

boss('Grindstone',"Old Grindstone",70,4000,12,1.2,18,True,
 ["Old Grindstone, the floor 70 boss. Teaches: leave the rings (the slam rolls out two rings, one after the other),",
  "step off the lane (rolls; from 50% bounces back), watch the landing marks (pebble toss)."],
 [atk('slam',700,1000,250,300,{'Shape':'Ring','Radius':3,'InnerRadius':1,'OnSelf':True},30,FollowUp='slam-wave',MaxRange=5,Weight=2,RecoveryDamageTaken=1),
  atk('slam-wave',0,1000,250,1600,{'Shape':'Ring','Radius':5,'InnerRadius':4,'OnSelf':True},24,FollowUpOnly=True),
  atk('roll',700,1100,600,1700,{'Shape':'Line','Length':8,'Width':3,'OnSelf':True},30,Knockback=12,Dash=True,MinRange=3,Weight=2,UntilPhase=0),
  atk('roll-bounce',700,1100,600,300,{'Shape':'Line','Length':8,'Width':3,'OnSelf':True},30,Knockback=12,Dash=True,MinRange=3,Weight=2,FromPhase=1,FollowUp='roll-back',RecoveryDamageTaken=1),
  atk('roll-back',300,1000,600,1700,{'Shape':'Line','Length':8,'Width':3,'OnSelf':True},30,Knockback=12,Dash=True,FollowUpOnly=True),
  atk('pebble-toss',600,1000,250,1100,C(Radius=0,Count=6,Spread=3),18,Weight=2)],
 [roar(msg='{0} pounds his chest. Moss everywhere!')],
 drops('GrindstoneHeart',[(390,20,40,1),(86,1,3,0.6)]),tint='140,140,130')

boss('Cindershell',"Cindershell, the Lava Tortoise",80,4700,13,1.0,18,True,
 ["Cindershell, the floor 80 boss. Teaches: follow the drawn paths (fireballs land on marked tiles), leave the ring",
  "(shell spin), watch the cracks (eruption). Phase 2 at 50%: three ember sprites."],
 [atk('fireball-volley',600,1000,300,1100,C(Radius=0,Count=5,Spread=3),24,Weight=2),
  atk('shell-spin',600,1000,600,1600,C(Radius=2,OnSelf=True),28,Knockback=10,MaxRange=4,Weight=2),
  atk('eruption',700,1100,300,1200,C(Radius=1,Count=4,Spread=4),26,Weight=2)],
 [roar(adds=3,pace=0.8,msg='{0} erupts! Little embers hop out.')],
 drops('CindershellPlate',[(82,1,3,1),(382,5,10,1)]),tint='80,60,50')

boss('EmberTwins',"The Ember Twins, Fen and Pip",90,5400,14,2.0,18,False,
 ["The Ember Twins, the floor 90 boss: Fen and Pip side by side, one health bar.",
  "Teaches: step out of both lanes (they dash up or down together; the gap between them is safe), leave the cross,",
  "keep track of them (they swap to another spot in a puff). From 50% a dash is followed by a cross."],
 [atk('mirror-dash',600,900,450,1300,{'Shape':'Line','Length':7,'Width':3,'Gap':1,'OnSelf':True},26,Axis='Vertical',Dash=True,MinRange=2,Weight=2,UntilPhase=0),
  atk('dash-then-cross',600,900,450,250,{'Shape':'Line','Length':7,'Width':3,'Gap':1,'OnSelf':True},26,Axis='Vertical',Dash=True,MinRange=2,Weight=2,FromPhase=1,FollowUp='fire-cross-follow',RecoveryDamageTaken=1),
  atk('fire-cross',600,1000,350,1300,{'Shape':'Cross','Length':5,'Width':1,'OnSelf':True},28,Weight=2),
  atk('fire-cross-follow',400,1000,350,1300,{'Shape':'Cross','Length':5,'Width':1,'OnSelf':True},28,FollowUpOnly=True),
  atk('swap',500,600,300,800,C(Radius=0,OnSelf=True),0,Teleport=4,Weight=1)],
 [roar(pace=0.8,msg='{0} stomp at once. The flames double!')],
 drops('TwinEmbers',[(82,2,4,1),(64,1,1,0.4)]),tint='240,120,40',
 HitWidth=3.5, Members=[{'Id':'fen','Offset':-1},{'Id':'pip','Offset':1}])

boss('Wyrmling',"The Magma Wyrmling",100,6200,15,1.8,20,True,
 ["The Magma Wyrmling, the floor 100 boss. Teaches: don't stand in front of it (breath cone), leave the half circle",
  "(tail sweep, the tail swings toward you), leave the circle (it flies up and lands where you were)."],
 [atk('breath-cone',700,1000,500,1300,{'Shape':'Cone','Length':6,'Width':7,'Offset':1,'OnSelf':True},32,MaxRange=7,Weight=2),
  atk('tail-sweep',600,1000,300,1300,{'Shape':'Arc','Radius':3,'OnSelf':True},26,Knockback=12,MaxRange=4,Weight=2),
  atk('fly-land',700,1200,300,1800,C(Radius=2,Tracks=True,Pinned=True),34,track=1400,Knockback=10,Weight=2,RecoveryDamageTaken=1.3)],
 [roar(pace=0.8,msg='{0} roars properly, for once!')],
 drops('WyrmlingHorn',[(848,3,6,1),(82,1,3,0.6)]),tint='190,50,30')

boss('Warden',"The Obsidian Warden",110,7000,16,1.5,20,True,
 ["The Obsidian Warden, the floor 110 boss. Teaches: watch the marked tiles (pillars), step out of its sight line (gaze beam),",
  "and from 50% stay inside (the edge of the floor closes in, then opens again)."],
 [atk('pillar-call',600,1000,250,1100,C(Radius=0,Count=7,Spread=4),30,Weight=2),
  atk('gaze',700,1000,500,1300,{'Shape':'Line','Length':9,'Width':1,'Offset':1,'OnSelf':True},32,MinRange=2,Weight=2),
  atk('arena-shrink',700,1300,400,1500,{'Shape':'Ring','Radius':9,'InnerRadius':5,'OnSelf':True},30,FromPhase=1,Weight=2)],
 [roar(pace=0.8,msg='{0} flares its eye. The floor darkens at the edges.')],
 drops('WardensEye',[(575,1,2,1),(337,1,2,0.5)]),tint='60,40,80')

# The Deep Heart: echoes of every earlier boss.
L=lambda **k:{'Shape':'Line','OnSelf':True,**k}
echo=[('mudmaw',dict(track=900,zone=C(Radius=1,Tracks=True,Pinned=True),dmg=26,kw=dict(MinRange=2))),
      ('rootmother',dict(zone=L(Length=7,Width=1,Offset=1),dmg=24,kw=dict(MaxRange=9))),
      ('rustvow',dict(zone={'Shape':'Cone','Length':3,'Width':5,'Offset':1,'OnSelf':True},dmg=28,kw=dict(MaxRange=4))),
      ('rimeback',dict(zone={'Shape':'Ring','Radius':4,'InnerRadius':2,'OnSelf':True},dmg=28,kw=dict(MaxRange=5))),
      ('glasswing',dict(zone={'Shape':'Cone','Length':5,'Width':5,'Offset':1,'OnSelf':True},dmg=24,kw=dict(SlowMs=1500,MaxRange=6))),
      ('choir',dict(zone={'Shape':'Bar','Length':6,'Width':1,'OnSelf':True},dmg=26,kw={})),
      ('grindstone',dict(zone=C(Radius=0,Count=6,Spread=3),dmg=22,kw={})),
      ('cindershell',dict(zone=C(Radius=1,Count=4,Spread=4),dmg=26,kw={})),
      ('embertwins',dict(zone={'Shape':'Cross','Length':5,'Width':1,'OnSelf':True},dmg=28,kw={})),
      ('wyrmling',dict(zone={'Shape':'Cone','Length':6,'Width':7,'Offset':1,'OnSelf':True},dmg=30,kw=dict(MaxRange=7))),
      ('warden',dict(zone=C(Radius=0,Count=7,Spread=4),dmg=28,kw={}))]
atks=[atk('pulse',600,1000,300,1200,{'Shape':'Ring','Radius':3,'InnerRadius':1,'OnSelf':True},30,MaxRange=5,Weight=3)]
for b,e in echo:
    atks.append(atk('echo-'+b,600,1000,300,1200,e['zone'],e['dmg'],track=e.get('track',0),Weight=1,**e['kw']))
# From 50%: echoes in pairs, the second straight after the first.
pairs=[('warden','embertwins'),('rimeback','glasswing'),('mudmaw','rootmother'),('cindershell','choir')]
for a,b in pairs:
    ea=next(x for x in atks if x['Id']=='echo-'+a); eb=next(x for x in atks if x['Id']=='echo-'+b)
    first=dict(ea); first.update({'Id':f'pair-{a}','FromPhase':1,'Weight':2,'RecoveryMs':250,'FollowUp':f'pair-{a}-{b}','RecoveryDamageTaken':1})
    second=dict(eb); second.update({'Id':f'pair-{a}-{b}','FollowUpOnly':True,'WindupMs':300,'HoldMs':1100,'RecoveryMs':1500})
    for k in ('MinRange','MaxRange','Weight'): second.pop(k,None)
    atks+= [first,second]
boss('DeepHeart',"The Deep Heart",120,8000,16,1.3,22,True,
 ["The Deep Heart, the floor 120 boss: the mines' heart remembers every boss you beat.",
  "Teaches: leave the ring (pulse), remember each boss (echoes of every earlier boss's signature move).",
  "From 50%: echoes come in pairs, back to back, and crystal shards join in."],
 atks,[roar(adds=3,pace=0.85,msg='{0} flares with every colour of the mines!',radius=3)],
 drops('DeepHeartShard',[(72,1,1,0.5),(74,1,1,0.05),(337,2,4,1)]),tint='200,120,220')
print('ok')

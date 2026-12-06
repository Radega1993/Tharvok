"""Build original TD balance seed. Run from bundle root (stdlib only)."""
from pathlib import Path
import json, csv
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Umbral/Resources/Umbral/Data'
def write(name, data): (out/(name+'.json')).write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
# sourceCardId is editorial provenance only. Stats are not TCG values.
raw=[
('defender','WZ1-027','Defensor del Bastión','Enano','Guerrero','03-enano.png',55,18,1.10,1.7,'physical',False,'none',0,0,0),
('archer','WZ1-031','Arquera de Hoja Clara','Elfo','Explorador','07-elfo.png',65,13,.70,3.8,'physical',True,'none',0,0,0),
('runemage','WZ1-028','Maestra Rúnica Enana','Enano','Mago','03-enano.png',85,22,1.25,3.0,'magic',False,'splash',.9,0,0),
('groshak','WZ2-046','Escaladora de Basalto','Groshak','Guerrero','08-groshak.png',95,40,1.50,1.8,'physical',False,'slow',.25,1.8,1),
('korax','WZ2-037','Arquera de Pluma Azur','Korax','Explorador','01-k-rax.png',100,22,.80,4.4,'physical',True,'none',0,0,1),
('lincer','WZ3-097','Tiradora del Farol Azul','Lincer','Explorador','02-lincer.png',90,30,1.40,5.0,'physical',True,'none',0,0,2),
('alchemist','WZ2-051','Destilador de Aceite','Goblin','Pícaro','10-goblin.png',70,9,1.20,3.1,'magic',False,'slow',.35,2.5,1),
('bard','WZ2-048','Baladista de la Brasa','Draxxis','Bardo','05-draxxis.png',80,0,1.00,2.8,'none',False,'hasteAura',.18,0,1),
('cleric','WZ2-004','Centinela de la Primera Luz','Humano','Clérigo','11-humano.png',90,0,1.00,2.8,'none',False,'damageAura',.18,0,2),
('necromancer','WZ2-022','Tejedora de Lamentos','Orco','Nigromante','09-orco.png',100,26,1.45,3.1,'magic',False,'splash',1.2,0,2),
('gnoll','WZ1-036','Guardián del Cubil','Gnoll','Guerrero','04-gnoll.png',65,14,.75,1.8,'physical',False,'none',0,0,1),
('orc','WZ2-053','Chocador de Sangre','Orco','Guerrero','09-orco.png',90,37,1.40,1.9,'physical',False,'none',0,0,2)]
keys=['id','sourceCardId','name','race','className','portrait','deployCost','damage','intervalSeconds','rangeTiles','damageType','targetsAir','effect','effectMagnitude','effectSeconds','unlockAfterRoute']
units=[dict(zip(keys,x),sprite=x[0]) for x in raw];write('units',{'schemaVersion':1,'items':units})
raw=[('raider','Saqueador',48,1.15,0,0,False,7,1),('runner','Corredor',32,1.9,0,0,False,6,1),('armored','Coraza errante',125,.85,.45,.05,False,12,2),('wraith','Espectro',90,1.15,.15,.45,False,11,1),('harpy','Hostigador alado',67,1.4,.05,0,True,10,1),('chieftain','Caudillo del paso',680,.65,.25,.15,False,75,5),('siege','Coloso del Umbral',1100,.52,.35,.20,False,110,6)]
keys=['id','name','hp','speedTilesPerSecond','physicalResist','magicResist','air','goldReward','leakDamage']
enemies=[dict(zip(keys,x),sprite=x[0]) for x in raw];write('enemies',{'schemaVersion':1,'items':enemies})
maps=[
('pass','Paso de la Vigilia','grass',[(0,3),(5,3),(5,8),(12,8),(12,4),(19,4)],[(2,2),(4,4),(6,6),(8,7),(10,9),(13,7),(14,3),(17,5),(3,6),(11,5)]),
('forest','Bosque del Fanal','grass',[(0,8),(4,8),(4,2),(9,2),(9,9),(15,9),(15,5),(19,5)],[(2,7),(5,7),(3,4),(6,3),(8,5),(10,7),(12,8),(14,7),(16,4),(18,6),(7,8)]),
('ridge','Cornisa de Basalto','ash',[(0,2),(7,2),(7,9),(11,9),(11,2),(16,2),(16,7),(19,7)],[(3,3),(6,4),(8,4),(6,8),(9,8),(10,5),(12,4),(14,3),(15,6),(18,6),(13,8)])]
def pt(t):return {'x':t[0],'y':t[1]}
routes=[]
for ri,(id,name,terrain,path,pads) in enumerate(maps):
 waves=[]
 for n in range(1,16):
    groups=[{'enemyId':'raider','count':5+n+ri*2,'intervalSeconds':.72,'startSeconds':0}]
    if n>=3:groups.append({'enemyId':'runner','count':2+n//3,'intervalSeconds':.55,'startSeconds':3})
    if n>=5:groups.append({'enemyId':'armored','count':1+n//5+ri,'intervalSeconds':1,'startSeconds':5})
    if n>=7:groups.append({'enemyId':'harpy','count':2+n//4,'intervalSeconds':.85,'startSeconds':7})
    if n>=9:groups.append({'enemyId':'wraith','count':2+n//4+ri,'intervalSeconds':.85,'startSeconds':9})
    if n in (10,15):groups.append({'enemyId':'siege' if ri==2 and n==15 else 'chieftain','count':1,'intervalSeconds':1,'startSeconds':12})
    waves.append({'number':n,'hpMultiplier':round(1+0.035*(n-1)+.12*ri,3),'clearGold':15+2*n,'groups':groups})
 routes.append({'id':id,'name':name,'routeIndex':ri,'width':20,'height':12,'terrain':terrain,'path':[pt(x) for x in path],'slots':[dict(pt(x),id=f'p{i+1:02}') for i,x in enumerate(pads)],'waves':waves,'startingGold':220+ri*20,'baseHp':20,'maxDeployed':8,'maxRoster':6,'unlockAfterRoute':ri})
write('routes',{'schemaVersion':1,'items':routes})
write('balance',{'schemaVersion':1,'tickHz':20,'maxBattleTier':3,'battleTierMultipliers':[1,1.5,2.1],'battleUpgradeCostMultipliers':[.65,1.05],'sellRefundFraction':.65,'maxPersistentRank':10,'persistentDamagePerRank':.03,'xpPerWave':10,'xpRankBase':70,'xpRankIncrement':25,'maxSpeedMultiplier':2,'slowCap':.50,'auraCap':.25,'minAttackIntervalSeconds':.20,'maxActiveEnemies':180,'maxActiveProjectiles':128})
with (root/'Docs'/'catalogo_unidades.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.DictWriter(f,fieldnames=list(units[0]),delimiter=';');w.writeheader();w.writerows(units)

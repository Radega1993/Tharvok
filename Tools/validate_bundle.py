import json, pathlib, wave
root=pathlib.Path(__file__).resolve().parents[1]
a=root/'Assets/Umbral';d=a/'Resources/Umbral/Data'
load=lambda n:json.loads((d/(n+'.json')).read_text())
units=load('units')['items'];enemies=load('enemies')['items'];routes=load('routes')['items']
for rows,folder in [(units,'Units'),(enemies,'Enemies')]:
 assert len({u['id'] for u in rows})==len(rows)
 for u in rows:assert (a/'Art'/folder/(u['sprite']+'.png')).exists(),u
for u in units:
 assert (root/'SourceArt/Portraits'/u['portrait']).exists()
 assert u['intervalSeconds']>0 and u['rangeTiles']>0
 assert u['deployCost']>0 and u['damage']>=0
 assert u['effect'] in {'none','splash','slow','hasteAura','damageAura'}
enemyids={e['id'] for e in enemies}
for r in routes:
 path=[(t['x'],t['y']) for t in r['path']]
 assert path[0][0]==0 and path[-1][0]==r['width']-1
 occupied=set()
 for (x,y),(xx,yy) in zip(path,path[1:]):
  assert (x==xx) != (y==yy)
  occupied.update((i,j) for i in range(min(x,xx),max(x,xx)+1) for j in range(min(y,yy),max(y,yy)+1))
 slots=[(t['x'],t['y']) for t in r['slots']]
 assert len(set(slots))==len(slots) and not occupied.intersection(slots)
 for x,y in slots+list(occupied):assert 0<=x<r['width'] and 0<=y<r['height']
 assert [w['number'] for w in r['waves']]==list(range(1,16))
 for w in r['waves']:
  for g in w['groups']:assert g['enemyId'] in enemyids and g['count']>0 and g['intervalSeconds']>0
for p in (a/'Audio').glob('*.wav'):
 with wave.open(str(p),'rb') as f:assert (f.getnchannels(),f.getframerate(),f.getsampwidth())==(1,48000,2)
print(f'PASS structural: {len(units)} units, {len(enemies)} enemies, {len(routes)} maps, {sum(len(r["waves"]) for r in routes)} waves; asset references and audio valid. No Unity execution/balance validation.')

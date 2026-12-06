"""Deterministic original prototype art and audio. Python 3 + Pillow. Run from bundle root."""
from PIL import Image, ImageDraw
from pathlib import Path
import random, math, wave, struct
root=Path(__file__).resolve().parents[1]/'Assets/Umbral'
art=root/'Art'
def save(im, folder, name):
    p=art/folder/(name+'.png');p.parent.mkdir(parents=True,exist_ok=True);im.save(p)
def unit(name,role,color,enemy=False):
    i=Image.new('RGBA',(96,96));d=ImageDraw.Draw(i)
    # Orthographic 3/4 board miniature, stable bottom-center pivot
    dark='#222a31';metal='#b6b3a0';skin='#be9470'
    if role=='brute': skin='#668db0'
    if role=='specter': skin='#88b8bd'
    d.ellipse((13,74,83,91),fill=(0,0,0,85))
    d.ellipse((19,65,77,86),fill='#303b3c',outline='#ad8c5f',width=3)
    if role in ['wing','fly']:
        d.polygon([(44,35),(9,18),(14,51),(34,62),(47,49),(87,18),(82,51),(62,62),(49,49)],fill=color,outline=dark,width=2)
    d.polygon([(32,55),(46,57),(44,76),(28,76)],fill=dark)
    d.polygon([(50,57),(64,55),(69,76),(53,76)],fill=dark)
    d.rounded_rectangle((27,33,69,65),radius=10,fill=color,outline=dark,width=3)
    d.polygon([(30,34),(18,42),(22,56),(35,50)],fill=metal,outline=dark,width=2)
    d.polygon([(66,34),(78,42),(74,56),(61,50)],fill=metal,outline=dark,width=2)
    d.ellipse((34,13,62,41),fill=skin,outline=dark,width=3)
    d.polygon([(33,25),(37,14),(48,9),(60,14),(64,25),(48,20)],fill=color,outline=dark,width=2)
    d.rectangle((40,28,43,30),fill=dark);d.rectangle((53,28,56,30),fill=dark)
    if role in ['wing','fly']: d.polygon([(45,30),(56,30),(54,39),(47,36)],fill='#e9c181',outline=dark)
    if role in ['archer','wing','crossbow']:
        d.arc((64,22,88,66),-95,95,fill='#e7c68b',width=4);d.line((75,23,75,66),fill='#eadcc4',width=2);d.line((62,44,89,44),fill=metal,width=3)
    elif role in ['mage','slow','support','specter']:
        d.line((79,17,68,73),fill='#89694c',width=5);d.ellipse((70,7,88,25),fill='#d9be77' if role=='support' else '#89d6ce',outline=dark,width=2)
    elif role=='brute':
        d.rectangle((70,20,86,34),fill=metal,outline=dark,width=2);d.line((78,32,61,67),fill='#947149',width=5)
    else:
        d.polygon([(65,62),(89,24),(85,17),(78,22),(59,57)],fill=metal,outline=dark,width=2);d.line((59,52,73,62),fill='#ad8c5f',width=4)
    if enemy: d.arc((19,65,77,86),0,180,fill='#e47d78',width=4)
    save(i,'Enemies' if enemy else 'Units',name)
units=[('defender','guard','#597b80'),('archer','archer','#597c49'),('runemage','mage','#6c648e'),('groshak','brute','#456a91'),('korax','wing','#596581'),('lincer','archer','#ad8054'),('alchemist','slow','#797d42'),('bard','support','#914c48'),('cleric','support','#b6a365'),('necromancer','specter','#536868'),('gnoll','guard','#906a4d'),('orc','brute','#768c52')]
for x in units: unit(*x)
for x in [('raider','guard','#94514b'),('runner','guard','#906547'),('armored','brute','#77747a'),('wraith','specter','#579291'),('harpy','fly','#93557d'),('chieftain','brute','#b15846'),('siege','brute','#624d6e')]:unit(*x,enemy=True)
# Seamless square tiles; map path/slots are authored separately, never inferred from art.
for name,base in [('grass','#566c47'),('dirt','#a28a62'),('stone','#777f80'),('water','#405f70'),('snow','#ccd7d2'),('ash','#635857')]:
    i=Image.new('RGBA',(64,64),base);d=ImageDraw.Draw(i);r=random.Random(name)
    rgb=i.getpixel((0,0))[:3]
    for _ in range(180):
        x,y=r.randrange(64),r.randrange(64);v=r.randint(-12,12);c=tuple(max(0,min(255,a+v)) for a in rgb)+(255,)
        d.rectangle((x,y,min(63,x+r.randrange(1,4)),min(63,y+1)),fill=c)
    save(i,'Terrain',name)
for name in ['platform','gate','tree','rock','crate','bridge']:
    i=Image.new('RGBA',(128,128));d=ImageDraw.Draw(i)
    if name=='platform':
        d.ellipse((7,22,121,111),fill='#424a44',outline='#bc9a62',width=5);d.ellipse((20,34,108,99),outline='#a79779',width=3)
    elif name=='gate':
        d.rectangle((17,25,111,105),fill='#747b79',outline='#292f34',width=4);d.rounded_rectangle((44,48,84,105),radius=18,fill='#302c2a');d.rectangle((12,12,37,39),fill='#9aa19b');d.rectangle((91,12,116,39),fill='#9aa19b')
    elif name=='tree':
        d.rectangle((55,70,73,113),fill='#765a40')
        for b in [(22,29,92,94),(45,12,111,79),(12,7,81,73)]:d.ellipse(b,fill='#42654d',outline='#263e33',width=3)
    elif name=='rock': d.polygon([(12,82),(24,38),(63,17),(104,43),(119,87),(68,110)],fill='#777f80',outline='#3d464a',width=4)
    elif name=='crate': d.rectangle((27,28,101,102),fill='#956c47',outline='#493628',width=5);d.line((29,30,98,99),fill='#c09a66',width=8);d.line((98,30,29,99),fill='#c09a66',width=8)
    else:
        d.rectangle((8,32,120,96),fill='#9c825b',outline='#453d30',width=4)
        for x in range(15,120,12):d.line((x,34,x,94),fill='#5d4e37',width=2)
    save(i,'Terrain',name)
# Exact UI pictograms, no text. Transparent backgrounds.
for name in ['gold','health','attack','range','speed','armor','magic','slow','air','upgrade','pause','play','double','lock','star','shield','settings','back','check','sell']:
    i=Image.new('RGBA',(64,64));d=ImageDraw.Draw(i);c='#e2c58c';w=5
    if name=='gold':d.ellipse((9,9,55,55),fill='#bf8a48',outline=c,width=5);d.ellipse((20,20,44,44),outline=c,width=3)
    elif name=='health':d.polygon([(32,55),(7,30),(7,18),(18,9),(32,19),(46,9),(57,18),(57,30)],fill='#d57370')
    elif name=='attack':d.polygon([(10,48),(45,10),(56,8),(54,19),(20,55)],fill=c);d.line((9,40,25,56),fill=c,width=5)
    elif name=='range':d.ellipse((8,8,56,56),outline=c,width=4);d.ellipse((22,22,42,42),outline=c,width=4);d.line((32,3,32,61),fill=c,width=3);d.line((3,32,61,32),fill=c,width=3)
    elif name in ['speed','double']:d.polygon([(8,16),(30,32),(8,48)],fill=c);d.polygon([(31,16),(55,32),(31,48)],fill=c)
    elif name in ['armor','shield']:d.polygon([(10,10),(32,5),(54,10),(50,40),(32,59),(14,40)],outline=c,width=5)
    elif name in ['magic','star']: 
        pts=[(32+ (26 if k%2==0 else 10)*math.cos(k*math.pi/5-math.pi/2),32+(26 if k%2==0 else 10)*math.sin(k*math.pi/5-math.pi/2)) for k in range(10)];d.polygon(pts,fill=c)
    elif name=='slow':d.ellipse((8,8,56,56),outline=c,width=4);d.line((32,32,32,15),fill=c,width=w);d.line((32,32,19,40),fill=c,width=w)
    elif name=='air':d.polygon([(7,13),(31,27),(57,9),(45,40),(32,54),(19,40)],outline=c,width=5)
    elif name=='upgrade':d.polygon([(32,6),(57,33),(43,33),(43,57),(21,57),(21,33),(7,33)],fill=c)
    elif name=='pause':d.rectangle((13,10,25,54),fill=c);d.rectangle((39,10,51,54),fill=c)
    elif name=='play':d.polygon([(15,8),(56,32),(15,56)],fill=c)
    elif name=='lock':d.arc((18,5,46,37),180,360,fill=c,width=5);d.rounded_rectangle((11,26,53,57),5,fill=c)
    elif name=='settings':d.ellipse((10,10,54,54),outline=c,width=7);d.ellipse((23,23,41,41),fill=c)
    elif name=='back':d.line((53,32,11,32),fill=c,width=w);d.line((11,32,30,13),fill=c,width=w);d.line((11,32,30,51),fill=c,width=w)
    elif name=='check':d.line((9,32,24,48,56,12),fill=c,width=7)
    else:d.line((10,32,54,32),fill=c,width=7)
    save(i,'UI',name)
for name in ['projectile','impact','aura','target']:
    i=Image.new('RGBA',(64,64));d=ImageDraw.Draw(i)
    if name=='projectile':d.ellipse((24,24,40,40),fill='#f3d49b');d.ellipse((17,17,47,47),outline='#b9965f',width=3)
    else:d.ellipse((5,5,59,59),outline=(183,213,198,180),width=4);d.ellipse((15,15,49,49),outline=(183,213,198,100),width=2)
    save(i,'FX',name)
# Own synthesized short audio UI cues, 48 kHz mono PCM; no borrowed music.
for name,fs,dur in [('click',(500,760),.10),('place',(260,520),.16),('hit',(105,170),.10),('kill',(380,620),.14),('upgrade',(440,660,880),.30),('wave',(220,330),.32),('victory',(330,440,550,660),.55),('defeat',(330,220,165),.45)]:
    p=root/'Audio'/(name+'.wav');p.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(p),'wb') as f:
        f.setparams((1,2,48000,0,'NONE','not compressed'))
        b=[]
        for n in range(int(48000*dur)):
            t=n/48000;seg=dur/len(fs);idx=min(len(fs)-1,int(t/seg));u=(t-idx*seg)/seg
            amp=min(u*15,1)*max(0,1-u)**1.5
            b.append(struct.pack('<h',int(6000*amp*math.sin(2*math.pi*fs[idx]*t))))
        f.writeframes(b''.join(b))

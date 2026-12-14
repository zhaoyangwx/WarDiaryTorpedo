const fs=require('fs'),assert=require('assert'),D=__dirname+'/',a=require('./done.json'),targets=[196,427,434,440,571],names=targets.map(i=>a[i].name),map='pc-port/content/regions/world',file='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json',src=fs.readFileSync(file,'utf8'),m=JSON.parse(src),b=fs.readFileSync(map+'.dat'),base=fs.readFileSync(D+'base.dat'),p=JSON.parse(fs.readFileSync(map+'.places.json'));
assert(b.equals(Buffer.from(m.CustomMap,'base64')));
function clean(arr){return arr.flatMap(t=>!names.includes(t.Name)?[t]:t.TileSprite>=386?[]:[{...t,Port:false}])}
const pp=clean(p);assert.equal(p.length-pp.length,12);assert.equal(pp.filter(p=>p.Port).length,750);
for(let i of targets){
for(let [x,y] of a[i].cut){let k=5+(x>>1)*1201+(y>>1),mask=3<<(6-2*(x&1)-4*(y&1));b[k]=(b[k]&~mask)|(base[k]&mask)}
let e=m.Events.find(e=>e.Id===i+172);assert(e.Definition.Type===3&&e.Definition.Position.X===a[i].ox*24+12);
e.Definition.Active=e.Exists=e.Enabled=false}
m.RegionalPlaces=clean(m.RegionalPlaces);m.CustomMap=b.toString('base64');m.Vessels=m.Vessels.filter(v=>![2426,2427,3080,3081].includes(v.Id));assert.equal(m.Vessels.length,3479);
let out=src.replace(JSON.parse(src).CustomMap,m.CustomMap);
for(let [key,next] of [['RegionalPlaces','RegionalHunt'],['Events','AirRaids'],['Vessels','Torpedoes']]){
let start=out.indexOf('"'+key+'": ['),end=out.indexOf('"'+next+'":',start);
assert(start>0&&end>start);let nl=key=='RegionalPlaces'?'\n':'\r\n';
out=out.slice(0,start)+'"'+key+'": '+JSON.stringify(m[key],null,2).replaceAll('\n',nl+'  ')+',\r\n  '+out.slice(end)}
assert.deepStrictEqual(JSON.parse(out),m);
fs.writeFileSync(map+'.dat',b);fs.writeFileSync(map+'.places.json',JSON.stringify(pp,null,2)+'\n');fs.writeFileSync(file,out)


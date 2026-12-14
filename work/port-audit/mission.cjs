const f=require('fs'),file='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json',a=f.readFileSync(__dirname+'/base.mission.json','utf8'),b=JSON.parse(f.readFileSync(file)),orig=JSON.parse(a);
const s=a.slice(0,a.indexOf('"RegionalPlaces"')).replace(orig.CustomMap,b.CustomMap)+'"RegionalPlaces": '+JSON.stringify(b.RegionalPlaces,null,2).replaceAll('\n','\n  ')+',\r\n  '+a.slice(a.indexOf('"RegionalHunt"'));
const m=JSON.parse(s);orig.CustomMap=b.CustomMap;orig.RegionalPlaces=b.RegionalPlaces;require('assert').deepStrictEqual(m,orig);
console.log(Object.keys(m.RegionalHunt).slice(0,20),s.length,m.Vessels.length);
f.writeFileSync(file,s)

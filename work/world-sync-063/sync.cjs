const fs=require('fs'),assert=require('assert').strict,base=__dirname+'/',p=base+'pc-port/user-data/',c=JSON.parse(fs.readFileSync(p+'海图/world.chart')),file=p+'关卡/自由猎杀·全球海域.mission.json',s=fs.readFileSync(base+'original.json','utf8'),m=JSON.parse(s);
assert.equal(c.Version,1);assert.equal(m.CustomMap.length,c.Terrain.length);assert.equal(m.TerrainEdits.length,0)
const start=s.indexOf('[',s.indexOf('"RegionalPlaces"')),end=s.lastIndexOf(']',s.indexOf('"RegionalHunt"'))+1
assert.deepEqual(JSON.parse(s.slice(start,end)),m.RegionalPlaces)
const nl=s.includes('\r\n')?'\r\n':'\n'
const arr=JSON.stringify(c.Places,null,2).replace(/[\u0080-\uffff]/g,ch=>'\\u'+ch.charCodeAt(0).toString(16).toUpperCase().padStart(4,'0')).replace(/\n/g,nl+'  ')
const out=(s.slice(0,start)+arr+s.slice(end)).replace(m.CustomMap,c.Terrain).replace(/"WrapX"\s*:\s*(?:true|false)/,'"WrapX":'+c.WrapX)
assert.deepEqual(JSON.parse(out),{...m,CustomMap:c.Terrain,RegionalPlaces:c.Places,WrapX:c.WrapX})
fs.writeFileSync(file,out)
console.log(c.Places.length,'records; preserved all non-chart fields')

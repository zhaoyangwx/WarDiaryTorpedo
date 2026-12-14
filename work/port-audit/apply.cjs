const fs=require('fs'),D=__dirname+'/',a=require('./fix.json').results,masks=require('./masks.json'),s=require('./finalscores.json'),assert=require('assert'),m=require('./fix.mission.json'),p=require('./fix.places.json'),b=fs.readFileSync(D+'fix.dat');
let tiles=new Map;
for(let o of a){
 assert(!s[o.i][2]&&!s[o.i][3]);
 o.tiles.forEach((t,j)=>{t.overlay=!!(masks[o.i]&(1<<j));tiles.set(t.x+','+t.y,t.overlay)});
}
for(let list of [p,m.RegionalPlaces]){
let n=0;for(let t of list)if(t.TileSprite>=386){
let k=[t.Position.X/24,t.Position.Y/24].join();if(tiles.has(k)){t.OverlayOnly=tiles.get(k);n++}}
assert.equal(n,tiles.size);assert.equal(list.filter(t=>t.Port).length,757)
}
assert(b.equals(Buffer.from(m.CustomMap,'base64')));
const norm=v=>[v.Name,v.Position.X,v.Position.Y,v.Port,v.TileSprite||0,!!v.OverlayOnly,v.QuarterTurns||0,!!v.MirrorX];
assert.deepStrictEqual(p.map(norm),m.RegionalPlaces.map(norm));
let origin=fs.readFileSync(D+'base.dat');
for(let x=1727;x<=2077;x++)assert(b.subarray(5+x*1201+403,5+x*1201+756).equals(origin.subarray(5+x*1201+403,5+x*1201+756)));
let mf=fs.readFileSync(D+'fix.mission.json','utf8').replace(/"RegionalPlaces": \[[\s\S]*?\r\n  \],/,'"RegionalPlaces": '+JSON.stringify(m.RegionalPlaces,null,2).replaceAll('\n','\r\n  ')+',');
assert.deepStrictEqual(JSON.parse(mf),m);
const base='pc-port/content/regions/world',paths=[base+'.dat',base+'.places.json','pc-port/user-data/关卡/自由猎杀·全球海域.mission.json'];
for(let [i,f] of paths.entries())assert(fs.readFileSync(f).equals(fs.readFileSync(D+['base.dat','base.places.json','base.mission.json'][i])));
fs.writeFileSync(paths[0],b);fs.writeFileSync(paths[1],JSON.stringify(p,null,2)+'\n');fs.writeFileSync(paths[2],mf);
fs.writeFileSync(D+'done.json',JSON.stringify(a));
console.log(tiles.size,a.filter(p=>p.tiles.length==2).length)

const fs=require('fs'),D=__dirname+'/',a=require('./data.json').results,b=fs.readFileSync(D+'base.dat'),p=require('./base.places.json'),m=require('./base.mission.json');
const merge=['Campana','Uddevalla'],key=(x,y)=>x*5000+y,cell=(x,y)=>5+(x>>1)*1201+(y>>1),shift=(x,y)=>6-2*(x&1)-4*(y&1),land=(x,y)=>(b[cell(x,y)]>>shift(x,y)&3)==3;
const used=new Set(p.filter(o=>o.TileSprite).map(o=>key(o.Position.X/24,o.Position.Y/24))),ships=new Set(),routes=new Set(),blocked=new Set();
for(const {Position:v} of m.Vessels)ships.add(key(Math.floor(v.X/24),Math.floor(v.Y/24)));
for(const r of m.CustomRoutes[0])r.forEach((v,i)=>{let u=r[(i+1)%r.length],n=Math.ceil(Math.hypot(v.X-u.X,v.Y-u.Y)/4);for(let j=0;j<n;j++)routes.add(key(Math.floor((v.X+(u.X-v.X)*j/n)/24),Math.floor((v.Y+(u.Y-v.Y)*j/n)/24)))});
const types=[
['S',386,387],['N',393,390],['S',392,391],
['E',386,387,388,389],['W',392,391,393,390],
['E',386,387,388,0],['W',392,391,0,390],['W',0,391,393,390]];
let changes=0;
for(const [i,o] of a.entries()){
const {ox,oy,name}=o; used.delete(key(ox,oy));o.i=i;
if(merge.includes(name)){o.tiles=[];o.dir='合并';continue}
let best;
for(let x=ox-3;x<=ox+3;x++)for(let y=oy-3;y<=oy+3;y++)for(const [dir,...ids] of types){
let h=ids.length/2,dist=Math.hypot(x+.5-ox,y+h/2-.5-oy);
if(dist>3.2||x<1||y<1||x>=2397||y>=1197||x>=1724&&x<2079&&y>=400&&y<757)continue;
let tiles=ids.map((id,k)=>({x:x+k%2,y:y+(k>>1),id,overlay:false})).filter(t=>t.id);
if(tiles.some(t=>used.has(key(t.x,t.y))||ships.has(key(t.x,t.y))))continue;
if(i===403&&dir!=='N')continue; let cost=dist*2.5+tiles.filter(t=>routes.has(key(t.x,t.y))).length*65,back=0,far=0,cut=[],sides=0;
for(let u=0;u<=4;u++)for(let v=-1;v<=2*h+1;v++){
let X=x*2+(dir=='W'?4-v:dir=='E'?v:u),Y=y*2+(dir=='N'?2-v:dir=='S'?v:u);
let l=land(X,Y);
if(v===-1||v===0){if(l)back++;else cost+=v===0?3:1;continue}
if(v===2*h+1&&!l)far++;
if(v>=(h===2?2:1)&&l){
 if(blocked.has(key(X,Y)))cost+=200;
 cut.push([X,Y]);cost+=v>2*h?8:3
}
if(h===2&&v===1&&!l)cost+=1;
if(h===2&&v===2&&l)cost-=2;
}
if(h===2&&tiles.length===3){
let k=ids.indexOf(0),z=y*2+(k>1?3:1),w=x*2+(k%2?3:1);
cost+=land(w,z)?25:2;
}
if(o.layout.startsWith(ids[0]+' '+ids[1]))cost-=.3;
if([37,63,403,469,630].includes(i)&&h===2)continue; if(back<5||far<3)cost+=30;
if(!best||cost<best.cost)best={x,y,dir,h,cost,cut,tiles,back,far};
}
if(!best)throw Error(name);
Object.assign(o,best);
for(const [X,Y] of o.cut){b[cell(X,Y)]&=~(1<<shift(X,Y));changes++}
for(const t of o.tiles){used.add(key(t.x,t.y));for(let j=0;j<=2;j++)for(let k=0;k<=2;k++)blocked.add(key(t.x*2+j,t.y*2+k))}
}
console.log(changes,a.filter(o=>o.cost>=30).length,a.filter(o=>o.tiles.some(t=>routes.has(key(t.x,t.y)))).map(o=>o.name),Object.entries(Object.groupBy(a,o=>o.dir)).map(([k,v])=>[k,v.length]));
const filled=[];
for(let o of a){
 if(!o.tiles.length)continue;
 let {dir,x,y}=o;
 let back=Array.from({length:5},(_,u)=>[2*x+(dir=='W'?4:dir=='E'?0:u),2*y+(dir=='N'?2:dir=='S'?0:u)]);
 if(back.filter(([X,Y])=>land(X,Y)).length>=3)continue;
 for(let [X,Y] of back.slice(1,4)){
 if(land(X,Y))continue;
 if(m.Vessels.some(({Position:v})=>Math.hypot(X*12-v.X,Y*12-v.Y)<22))continue;
 if([0,-1].some(dx=>[0,-1].some(dy=>routes.has(key((X+dx)>>1,(Y+dy)>>1)))))continue;
 if(a.some(z=>z.cut?.some(([i,j])=>X===i&&Y===j)))continue;
 b[cell(X,Y)]|=3<<shift(X,Y);filled.push([o.i,X,Y]);
 }
}
fs.writeFileSync(D+'filled.json',JSON.stringify(filled));

let index=new Map(a.map(o=>[key(o.ox,o.oy),o]));
function patch(arr){return arr.flatMap(v=>{
if(v.Port&&merge.includes(v.Name))return [{...v,Port:false}];
let o=v.TileSprite>=386&&index.get(key(v.Position.X/24,v.Position.Y/24));
if(!o)return [v];
return o.tiles.map(t=>({...v,Position:{X:t.x*24,Y:t.y*24},TileSprite:t.id,OverlayOnly:t.overlay}))
})}
fs.writeFileSync(D+'fix.dat',b);fs.writeFileSync(D+'fix.places.json',JSON.stringify(patch(p),null,2)+'\n');
fs.writeFileSync(D+'fix.json',JSON.stringify({results:a}));
m.RegionalPlaces=patch(m.RegionalPlaces);m.CustomMap=b.toString('base64');
let orig=fs.readFileSync(D+'base.mission.json','utf8');
fs.writeFileSync(D+'fix.mission.json',orig.replace(/"CustomMap": "[^"]*"/,'"CustomMap": "'+m.CustomMap+'"').replace(/"RegionalPlaces": \[[\s\S]*?\r\n  \],/,'"RegionalPlaces": '+JSON.stringify(m.RegionalPlaces,null,2).replaceAll('\n','\r\n  ')+','))






const fs=require('fs'),assert=require('assert').strict
const file='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json',raw=fs.readFileSync(file,'utf8'),m=JSON.parse(raw)
const b=Buffer.from(m.CustomMap,'base64'),W=4800,H=2400,N=W*H
assert(m.WrapX&&b.length===2883606&&m.Vessels.length===3479)
const old=p=>p.X>=41448&&p.X<49848&&p.Y>=9672&&p.Y<18120
const all=m.RegionalPlaces.filter(p=>p.Port&&!p.TileSprite).map(p=>({...p.Position,name:p.Name}))
const ports=all.filter(p=>!old(p)),air=m.Events.filter(e=>e.Definition.Type===3).map(e=>({...e.Definition.Position,r:e.Definition.Width}))
const stores=m.Vessels.filter(v=>v.Type===14),prior=stores.map(v=>v.Position)
const dx=(x,y)=>x-y-57600*Math.round((x-y)/57600),d2=(a,b)=>dx(a.X,b.X)**2+(a.Y-b.Y)**2
const index=(x,y)=>y*W+(x+W)%W,point=i=>({X:i%W*12,Y:Math.floor(i/W)*12})
const cell=new Uint8Array(N),ocean=new Uint8Array(N),q=new Int32Array(N)
for(let y=0;y<H;y++)for(let x=0;x<W;x++)cell[y*W+x]=b[5+(x>>1)*1201+(y>>1)]>>(6-4*(y%2)-2*(x%2))&3
let n=0
function push(i){if(!ocean[i]&&cell[i]<3){ocean[i]=1;q[n++]=i}}
push(index(2200,1200))
for(let j=0;j<n;j++){let i=q[j],x=i%W;push(i-W);push(i+W);push(x===0?i+W-1:i-1);push(x===W-1?i-W+1:i+1)}
assert(n>N*.5)
const seen=new Int32Array(N),steps=new Uint16Array(N),candidates=new Map(),reachable=ports.map(()=>[])
let serial=0
for(let k=0;k<ports.length;k++){
 const p=ports[k],px=Math.round(p.X/12),py=Math.round(p.Y/12)
 let seed=-1,dist=9*9
 for(let y=-8;y<=8;y++)for(let x=-8;x<=8;x++){let i=index(px+x,py+y);if(ocean[i]&&x*x+y*y<dist){dist=x*x+y*y;seed=i}}
 if(seed<0)continue
 serial++;n=1;q[0]=seed;seen[seed]=serial;steps[seed]=0
 function visit(j,s){if(ocean[j]&&seen[j]!==serial){seen[j]=serial;steps[j]=s;q[n++]=j}}
 for(let t=0;t<n;t++){
  let i=q[t],x=i%W,y=Math.floor(i/W),s=steps[i]
  if(s<90){visit(i-W,s+1);visit(i+W,s+1);visit(x===0?i+W-1:i-1,s+1);visit(x===W-1?i-W+1:i+1,s+1)}
  if(x%2||y%2||s<26)continue
  let a=point(i),dd=d2(a,p)
  if(dd<350**2||dd>780**2||old(a))continue
  if(!candidates.has(i)){
   let safe=true,shore=Infinity
   for(let v=-15;v<=15;v++)for(let u=-15;u<=15;u++){
    if(cell[index(x+u,y+v)]===3)shore=Math.min(shore,u*u+v*v)
   }
   if(shore<16||y<16||y>=H-16)safe=false
   if(safe&&(all.some(h=>d2(h,a)<350**2)||air.some(h=>d2(h,a)<(h.r+48)**2)||prior.some(h=>d2(h,a)<480**2)))safe=false
   if(safe&&m.Vessels.some(h=>d2(h.Position,a)<100**2))safe=false
   candidates.set(i,safe?{a,shore:Math.min(25,Math.sqrt(shore))*12,links:[]}:null)
  }
  let c=candidates.get(i);if(!c)continue
  let land=0
  for(let z=1;z<32;z++)if(cell[index(Math.round(x+dx(p.X,a.X)*z/384),Math.round(y+(p.Y-a.Y)*z/384))]===3)land++
  const link={k,dist:Math.sqrt(dd),road:s*12,land}
  c.links.push(link);reachable[k].push(c)
 }
}
const list=[...candidates.values()].filter(Boolean)
for(let c of list){
 c.links.sort((a,b)=>a.dist-b.dist)
 let l=c.links[0]
 c.score=(cell[index(c.a.X/12,c.a.Y/12)]<2?20:0)+(l.land>=2?92:0)+Math.min(l.land,6)*3-Math.abs(l.dist-460)*.17-Math.abs(c.shore-72)*.35-l.road*.035
}
const picked=[],covered=new Set()
function choose(c){picked.push(c);for(let l of c.links)covered.add(l.k)}
for(let spacing of [540,420]){
 for(let k of ports.map((_,i)=>i).sort((a,b)=>reachable[a].length-reachable[b].length)){
  if(covered.has(k)||picked.length>=450)continue
  let best=null,score=-Infinity
  for(let c of reachable[k]){
   const s=c.score+22*c.links.filter(l=>!covered.has(l.k)).length
   if(s<=score||picked.some(t=>d2(t.a,c.a)<spacing**2))continue
   best=c;score=s
  }
  if(best)choose(best)
 }
}
for(let c of list.sort((a,b)=>b.score-a.score)){
 if(picked.length>=395||c.links[0].dist>550||c.shore>150||c.links[0].land<2)continue
 if(picked.some(t=>d2(t.a,c.a)<680**2))continue
 if(c.links.every(l=>picked.some(t=>d2(t.a,ports[l.k])<500**2)))continue
 choose(c)
}
// Prefer a nearby cove while preserving every previously served harbour.
for(let i=0;i<picked.length;i++){
 const current=picked[i],required=current.links.filter(l=>!picked.some(c=>c!==current&&c.links.some(t=>t.k===l.k)))
 const choices=reachable[(required[0]||current.links[0]).k]
 let best=current
 function quality(c){
  let nearest=all.reduce((h,p)=>d2(p,c.a)<d2(h,c.a)?p:h)
  let blocks=0
  for(let j=3;j<28;j++){
   let x=Math.round((c.a.X+dx(nearest.X,c.a.X)*j/32)/12),y=Math.round((c.a.Y+(nearest.Y-c.a.Y)*j/32)/12)
   if(cell[index(x,y)]===3)blocks++
  }
  return c.score+(blocks>=2?120:0)-Math.max(0,c.shore-84)*.72
 }
 let score=quality(best)
 for(let c of choices){
  if(c===current||!required.every(l=>c.links.some(t=>t.k===l.k))||c.links[0].dist>670)continue
  let value=quality(c)
  if(value>score&&!picked.some(o=>o!==current&&d2(o.a,c.a)<480**2)){best=c;score=value}
 }
 picked[i]=best
}
covered.clear()
for(let c of picked)for(let l of c.links)covered.add(l.k)
let id=Math.max(...m.Vessels.map(x=>x.Id)),eid=Math.max(...m.Events.map(x=>x.Id))
let ships=[],events=[]
for(let c of picked){
 let v=structuredClone(stores.at(-1)),e=structuredClone(m.Events.filter(x=>x.Definition.Type===1).at(-1))
 v.Id=++id;e.Id=++eid;v.Position=e.Definition.Position=c.a;ships.push(v);events.push(e)
}
let unserved=ports.filter((_,i)=>!covered.has(i))
console.log({ports:ports.length,added:picked.length,covered:covered.size,blocked:picked.filter(c=>c.links[0].land>=2).length,far:picked.filter(c=>c.links[0].dist>620).length,none:reachable.filter(x=>x.length===0).length,unserved:unserved.slice(0,30).map(p=>p.name)})
const nl=raw.includes('\r\n')?'\r\n':'\n'
function append(s,key,items){
 let start=s.indexOf('[',s.indexOf('"'+key+'"')),end=s.indexOf('\n  ]',start)
 assert.deepEqual(JSON.parse(s.slice(start,end+4)),m[key])
 let str=items.map(a=>JSON.stringify(a,null,2).replace(/\n/g,nl+'    ')).join(','+nl+'    ')
 return s.slice(0,end).trimEnd()+','+nl+'    '+str+nl+s.slice(end+1)
}
let out=append(append(raw,'Vessels',ships),'Events',events)
m.Vessels.push(...ships);m.Events.push(...events);assert.deepEqual(JSON.parse(out),m)
fs.writeFileSync(__dirname+'/updated.json',out)
fs.writeFileSync(__dirname+'/report.json',JSON.stringify({unserved,ships:picked.map(c=>({...c,links:c.links.map(l=>({...l,name:ports[l.k].name}))}))},null,2))

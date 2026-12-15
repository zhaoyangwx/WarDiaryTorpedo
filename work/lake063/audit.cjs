const fs=require('fs'),assert=require('assert').strict
const file='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json',raw=fs.readFileSync(file,'utf8'),m=JSON.parse(raw)
const b=Buffer.from(m.CustomMap,'base64'),W=4800,H=2400,N=W*H
assert(m.WrapX&&b.length===2883606)
const id=new Int32Array(N),q=new Int32Array(N)
for(let y=0;y<H;y++)for(let x=0;x<W;x++)if((b[5+(x>>1)*1201+(y>>1)]>>(6-4*(y%2)-2*(x%2))&3)===3)id[y*W+x]=-1
let n=0,k=0,sizes={}
function push(i){if(id[i]===0){id[i]=k;q[n++]=i}}
for(let start=0;start<N;start++){
 if(id[start])continue
 k++;n=0;push(start)
 for(let j=0;j<n;j++){let i=q[j],x=i%W;push(i-W);push(i+W);push(x===0?i+W-1:i-1);push(x===W-1?i-W+1:i+1)}
 sizes[k]=n
}
const area=p=>id[Math.round(p.Y/12)*W+Math.round(p.X/12)%W],ocean=area(m.Vessels[0].Position)
const groups={},ports=m.RegionalPlaces.filter(p=>p.Port&&!p.TileSprite)
for(let v of m.Vessels){let a=area(v.Position);if(a===ocean)continue;(groups[a]??=[]).push(v)}
const nearest=p=>ports.reduce((x,y)=>Math.hypot(x.Position.X-p.X,x.Position.Y-p.Y)<Math.hypot(y.Position.X-p.X,y.Position.Y-p.Y)?x:y).Name
console.log('sea',ocean,sizes[ocean],Object.keys(groups).length)
for(const [a,g] of Object.entries(groups))console.log(a,sizes[a],g.length,[...new Set(g.map(v=>v.Type))],[...new Set(g.map(v=>nearest(v.Position)))].slice(0,25),g[0].Position)
const gone=Object.values(groups).flat(),ids=new Set(gone.map(v=>v.Id))
for(let v of gone)console.log(v.Id,v.Position,v.Route,v.EventId,v.Active,v.Anchored,v.Dynamic)
console.log('refs',m.Vessels.filter(v=>ids.has(v.TargetId)||ids.has(v.EscortLeaderId)).length,m.Events.filter(e=>ids.has(e.ShipOffset)).length)
console.log('nonsea route points',Object.entries(m.CustomRoutes).map(([s,rs])=>[s,rs.flat().filter(p=>area(p)>1).length]))
console.log('inland events',m.Events.filter(e=>area(e.Definition.Position)>1).map(e=>[e.Id,e.Definition.Type]))
console.log('inland ports',ports.filter(p=>area(p.Position)>1).map(p=>p.Name))
console.log('black sea',ports.filter(p=>/Odessa|Sochi|Batumi|Novorossi|Sevastopol|Odesa/.test(p.Name)).map(p=>[p.Name,area(p.Position)]))
console.log('largest',Object.entries(sizes).sort((a,b)=>b[1]-a[1]).slice(0,8))
assert(gone.length===10&&gone.every(v=>v.Type===8&&v.Anchored&&v.Route===-1&&v.EventId===-1))
assert(!m.Events.some(e=>e.Definition.Parameters.some(x=>ids.has(e.ShipOffset+x))))
assert(!m.Vessels.some(v=>ids.has(v.EscortLeaderId)||ids.has(v.TargetId)))
const start=raw.indexOf('[',raw.indexOf('"Vessels"')),end=raw.indexOf('\n  ]',start)+4
const source=raw.slice(start,end),entries=source.split(/(?<=\}),\r?\n(?=    \{)/)
assert.equal(entries.length,m.Vessels.length)
const out=raw.slice(0,start)+entries.filter((_,i)=>!ids.has(m.Vessels[i].Id)).join(source.includes('\r\n')?',\r\n':',\n')+raw.slice(end)
m.Vessels=m.Vessels.filter(v=>!ids.has(v.Id))
assert.deepEqual(JSON.parse(out),m)
assert(m.Vessels.every(v=>area(v.Position)===ocean))
fs.writeFileSync(__dirname+'/test/'+file,out)
console.log('remaining',m.Vessels.length,'supplies',m.Vessels.filter(v=>v.Type===14).length)

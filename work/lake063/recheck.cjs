const fs=require('fs'),assert=require('assert').strict
const file='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json',raw=fs.readFileSync(file,'utf8'),m=require('./before.json');assert.equal(m.CustomMap,JSON.parse(raw).CustomMap)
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
const sea8=new Uint8Array(N)
let tail=1;q[0]=id.indexOf(ocean);sea8[q[0]]=1
for(let j=0;j<tail;j++){let i=q[j],x=i%W;for(let u of [x===0?W-1:-1,0,x===W-1?1-W:1])for(let v of [-W,0,W]){let t=i+u+v;if(id[t]>0&&!sea8[t]){sea8[t]=1;q[tail++]=t}}}
let svg='<svg xmlns="http://www.w3.org/2000/svg" width="990" height="660"><rect width="100%" height="100%" fill="#10232e"/><g font-family="Microsoft YaHei, sans-serif" fill="white" font-size="15">'
let idx=0
for(let [a,g] of Object.entries(groups)){
 let p=g[0].Position,x=Math.round(p.X/12),y=Math.round(p.Y/12),d=1000,diag=[],pair,land=1000
 let ox=idx%3*330+6,oy=Math.floor(idx/3)*304+8
 svg+='<text x="'+ox+'" y="'+(oy+17)+'">'+nearest(p)+'   '+p.X+', '+p.Y+'</text>'
 for(let v=y-12;v<=y+12;v++)for(let u=x-14;u<=x+14;u++){
 let t=v*W+u,l=id[t]
 if(l==a)for(let j=-12;j<=12;j++)for(let h=-12;h<=12;h++){
 let r=t+j*W+h
 if(id[r]!=ocean)continue
 if(Math.hypot(j,h)<d){d=Math.hypot(j,h);pair=[u,v,u+h,v+j]}
 if(Math.abs(j)==1&&Math.abs(h)==1)diag.push([u,v,u+h,v+j])
 if(!j||!h)land=Math.min(land,Math.abs(j+h)-1)
 }
 svg+='<rect x="'+(ox+(u-x+14)*11)+'" y="'+(oy+25+(v-y+12)*11)+'" width="10.7" height="10.7" fill="'+(l<0?'#50804c':l==a?'#33e1ea':l==ocean?'#125591':'#869dad')+'"/>'
 }
 for(let ship of g)svg+='<circle cx="'+(ox+(ship.Position.X/12-x+14.5)*11)+'" cy="'+(oy+25+(ship.Position.Y/12-y+12.5)*11)+'" r="4" fill="gold" stroke="#402900"/>'
 console.log(nearest(p),'8way',sea8[y*W+x], 'distance',d,pair,'minland',land,'diag',diag.length)
 idx++
}
fs.writeFileSync(__dirname+'/water.svg',svg+'<text x="10" y="643">深蓝：外海连通水域　亮青：原油轮所在水域　绿：陆地　黄点：已移除油轮　灰蓝：其他封闭水域　每格 12 世界单位</text></g></svg>')
const pairs=[]
for(const [a,g] of Object.entries(groups)){
 let p=g[0].Position,x=Math.round(p.X/12),y=Math.round(p.Y/12)
 for(let v=y-15;v<=y+15;v++)for(let u=x-15;u<=x+15;u++)if(id[v*W+u]==a)
 for(let j=-7;j<=7;j++)for(let h=-7;h<=7;h++)if(id[(v+j)*W+u+h]===ocean&&Math.hypot(j,h)<=4)
 pairs.push([+a,(u+h)*12,(v+j)*12,u*12,v*12])
}
fs.writeFileSync(__dirname+'/pairs.json',JSON.stringify(pairs))

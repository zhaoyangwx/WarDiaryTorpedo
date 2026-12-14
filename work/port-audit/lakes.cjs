const fs=require('fs'),a=require('./done.json'),b=fs.readFileSync('pc-port/content/regions/world.dat'),m=require('./../../pc-port/user-data/关卡/自由猎杀·全球海域.mission.json');
function area(p){
let x=p.x*2+(p.dir=='E'?5:p.dir=='W'?-1:2),y=p.y*2+(p.dir=='S'?3:p.dir=='N'?-1:2);
let q=new Set([x*5000+y]);for(let k of q){for(let v of [k+1,k-1,k+5000,k-5000]){let X=Math.floor(v/5000),Y=v%5000;if((b[5+(X>>1)*1201+(Y>>1)]>>(6-2*(X&1)-4*(Y&1))&3)!==3)q.add(v)}}
return q}
for(let i of require('./closed.json')){let p=a[i],q=area(p);let inLake=v=>q.has(Math.round(v.X/12)*5000+Math.round(v.Y/12));
console.log(p.name,q.size,m.Vessels.filter(v=>inLake(v.Position)).map(v=>v.Id),m.Events.filter(v=>v.Definition.Type==3&&Math.hypot(v.Definition.Position.X/24-p.ox-.5,v.Definition.Position.Y/24-p.oy-.5)<1).map(v=>v.Id))}

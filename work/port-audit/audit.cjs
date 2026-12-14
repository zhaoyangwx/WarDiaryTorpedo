const fs=require('fs'),dir='pc-port/content/regions/',out='work/port-audit/';
function load(stem){
 const data=fs.readFileSync(stem+'.dat'), rows=data.readUInt16BE(3);
 const places=JSON.parse(fs.readFileSync(stem+'.places.json','utf8').replace(/^\uFEFF/,''));
 const ports=places.filter(p=>p.Port&&!p.TileSprite).map(p=>({name:p.Name,x:p.Position.X/24,y:p.Position.Y/24,tiles:[]}));
 const tiles=places.filter(t=>t.TileSprite>=386);
 for(const t of tiles){
  let x=t.Position.X/24,y=t.Position.Y/24;
  let p=ports.find(p=>p.name===t.Name)??ports.reduce((a,b)=>Math.hypot(x-a.x,y-a.y)<Math.hypot(x-b.x,y-b.y)?a:b);
  p.tiles.push({x,y,id:t.TileSprite,overlay:!!t.OverlayOnly});
 }
 function sample(x,y){return data[5+(x>>1)*rows+(y>>1)]>>(6-2*(x&1)-4*(y&1))&3}
 return {ports,sample,places};
}
const ref=load(dir+'bay-andaman-southeast'),prior=load('work/southeast-double/bay-andaman-southeast'),world=load(dir+'world');
const key=(x,y)=>x+':'+y;
function describe(p){
 const x=Math.min(...p.tiles.map(t=>t.x)),y=Math.min(...p.tiles.map(t=>t.y));
 const tiles=p.tiles.map(t=>({...t,x:t.x-x,y:t.y-y})).sort((a,b)=>a.y-b.y||a.x-b.x);
 const width=1+Math.max(...tiles.map(t=>t.x)),height=1+Math.max(...tiles.map(t=>t.y));
 const layout=Array.from({length:height},(_,j)=>Array.from({length:width},(_,i)=>{const t=tiles.find(t=>t.x===i&&t.y===j);return t?t.id+(t.overlay?'*':''):'—'}).join(' ')).join(' / ');
 return {x,y,tiles,width,height,layout};
}
const templates=[],records=[];
for(const p of ref.ports){
 const q=prior.ports.find(q=>Math.hypot(q.x-p.x,q.y-p.y)<.2)??prior.ports.find(q=>q.name===p.name);
 const d=describe(p),b=describe(q);
 const shifted=!p.tiles.some(t=>t.x===b.x&&t.y===b.y);
 const retained=p.tiles.find(t=>t.overlay);
 const moved=retained&&(retained.x!==b.x||retained.y!==b.y);
 let changes=0;
 for(let i=-4;i<=7;i++)for(let j=-4;j<=7;j++)if(prior.sample(2*d.x+i,2*d.y+j)!==ref.sample(2*d.x+i,2*d.y+j))changes++;
 records.push({name:p.name,old:b.layout,oldX:b.x,oldY:b.y,layout:d.layout,x:d.x,y:d.y,shifted,moved:!!moved,changes,anchor:retained?key(retained.x,retained.y):''});
 if(d.tiles.length>1)templates.push({...d,name:p.name});
}
const ports=world.ports.filter(p=>!ref.ports.some(q=>Math.hypot(p.x-q.x-1727,p.y-q.y-403)<.01));
console.log('ref',records.length,'old single',records.filter(r=>!r.old.includes(' ')).length,'no overlap',records.filter(r=>r.shifted).map(r=>r.name),'overlay moved',records.filter(r=>r.moved).length,'terrain changed',records.filter(r=>r.changes).length);
console.log('world',ports.length,ports.filter(p=>p.tiles.length!==1).length);
console.log(Object.entries(Object.groupBy(records,r=>r.layout)).map(([k,v])=>[k,v.length]));
const occupied=new Set(world.places.filter(p=>p.TileSprite).map(p=>key(p.Position.X/24,p.Position.Y/24)));
const points=[];
for(let j=-3;j<=7;j++)for(let i=-3;i<=7;i++){
 const dist=Math.max(Math.abs(i-1.5),Math.abs(j-1.5));
 points.push({i,j,weight:dist<=2?4:dist<=3?2:1});
}
const sum=points.reduce((s,p)=>s+p.weight,0);
function terrain(map,x,y){return points.map(p=>map.sample(x*2+p.i,y*2+p.j)===3?1:0)}
for(const t of templates)t.land=terrain(ref,t.x,t.y);
const taken=new Set(),results=[];
for(const p of ports){
 const old=p.tiles[0],ox=old.x,oy=old.y;
 let best=null,local=null;
 for(let dy=-4;dy<=4;dy++)for(let dx=-4;dx<=4;dx++){
  const x=ox+dx,y=oy+dy;
  if(x<2||y<2||x>2395||y>1195)continue;
  const land=terrain(world,x,y);
  for(const t of templates){
   const cx=x+t.width/2,cy=y+t.height/2;
   const distance=Math.hypot(cx-ox-.5,cy-oy-.5);
   if(distance>3.65||Math.hypot(cx-p.x,cy-p.y)>5.5)continue;
   if(t.tiles.some(c=>{const a=x+c.x,b=y+c.y;return (a!==ox||b!==oy)&&occupied.has(key(a,b))||taken.has(key(a,b))||a>=1727&&a<2077&&b>=403&&b<755}))continue;
   let diff=0;
   for(let k=0;k<points.length;k++)if(land[k]!==t.land[k])diff+=points[k].weight;
      let exitWater=0,backLand=0,edgeDiff=0,edgeCount=0;
   for(const c of t.tiles)for(const [vx,vy] of [[-1,0],[1,0],[0,-1],[0,1]]){
    if(t.tiles.some(b=>b.x===c.x+vx&&b.y===c.y+vy))continue;
    for(let k=-1;k<=1;k++){
     const u=2*c.x+1+vx*2+vy*k,v=2*c.y+1+vy*2+vx*k;
     const a=world.sample(x*2+u,y*2+v)===3,b=ref.sample(t.x*2+u,t.y*2+v)===3;
     if(a&&b)backLand++;
     if(!a&&!b)exitWater++;
     edgeDiff+=Number(a!==b);edgeCount++;
    }
   }
   const weak=backLand<4||exitWater<4;
   const error=.5*diff/sum+.5*edgeDiff/edgeCount;
   const score=(weak?1:0)+error+distance*.044+Math.hypot(cx-p.x,cy-p.y)*.009;
   const overlap=t.tiles.some(c=>x+c.x===ox&&y+c.y===oy);
   const candidate={x,y,weak,score,error,distance,overlap,t};
   if(!best||best.score>score)best=candidate;
   if(overlap&&(!local||local.score>score))local=candidate;
  }
 }
 if(!best)throw Error(p.name);
 const {x,y,t,overlap,distance,error}=best;
 const tiles=t.tiles.map(c=>({...c,x:c.x+x,y:c.y+y}));
 for(const c of tiles)taken.add(key(c.x,c.y));
 const category=best.weak||error>.15?'岸线复核':!overlap?'移位重组':'原格扩拼';
 results.push({name:p.name,ox,oy,id:old.id,overlay:old.overlay,x,y,layout:t.layout,example:t.name,category,error:Math.round(error*1000)/10,distance:+distance.toFixed(2),overlap,localError:local?Math.round(local.error*1000)/10:'',tiles});
}
console.log('groups',Object.entries(Object.groupBy(results,r=>r.category)).map(([k,v])=>[k,v.length]),'overlay',results.filter(r=>r.overlay).length,'moved',results.filter(r=>!r.overlap).length);
console.log(results.slice(0,10).map(r=>[r.name,r.layout,r.example,r.error,r.category]));
fs.writeFileSync(out+'data.json',JSON.stringify({records,results}));



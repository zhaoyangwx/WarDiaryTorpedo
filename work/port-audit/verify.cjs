const fs=require('fs'),{results:a,records:r}=require('./fix.json'),s=require('./scores.json'),b=fs.readFileSync('pc-port/content/regions/world.dat');
const W=4800,H=2400,n=W*H,q=new Int32Array(n),sea=new Uint8Array(n);
let h=0,t=0;
function add(i){if(sea[i])return;let x=i%W,y=i/W|0;if((b[5+(x>>1)*1201+(y>>1)]>>(6-2*(x&1)-4*(y&1))&3)==3)return;sea[i]=1;q[t++]=i}
for(let x of [300,1950,3350,4550])add(1200*W+x);
while(h<t){let i=q[h++];if(i%W)add(i-1);if(i%W<W-1)add(i+1);if(i>=W)add(i-W);if(i<n-W)add(i+W)}
let places=require('../../pc-port/content/regions/world.places.json'),ports=places.filter(p=>p.Port),map=new Set;
for(let p of ports){
let tiles=places.filter(u=>u.TileSprite>=386&&u.Name===p.Name&&Math.hypot(u.Position.X-p.Position.X,u.Position.Y-p.Position.Y)<200);
if(!tiles.length)tiles=places.filter(u=>u.TileSprite>=386&&Math.hypot(u.Position.X-p.Position.X,u.Position.Y-p.Position.Y)<120);
if(!tiles.some(z=>{for(let x=-1;x<=3;x++)for(let y=-1;y<=3;y++)if(sea[(z.Position.Y/12+y)*W+z.Position.X/12+x])return true;return false}))map.add(p.Name)}
console.log(ports.length,[...map]);


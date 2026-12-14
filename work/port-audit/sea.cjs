const fs=require('fs'),{results:a,records:r}=require('./fix.json'),s=require('./scores.json'),b=fs.readFileSync('work/port-audit/fix.dat');
const W=4800,H=2400,n=W*H,q=new Int32Array(n),sea=new Uint8Array(n);
let h=0,t=0;
function add(i){if(sea[i])return;let x=i%W,y=i/W|0;if((b[5+(x>>1)*1201+(y>>1)]>>(6-2*(x&1)-4*(y&1))&3)==3)return;sea[i]=1;q[t++]=i}
for(let x of [300,1950,3350,4550])add(1200*W+x);
while(h<t){let i=q[h++];if(i%W)add(i-1);if(i%W<W-1)add(i+1);if(i>=W)add(i-W);if(i<n-W)add(i+W)}
let closed=a.filter(p=>p.tiles.length&&!sea[(p.y*2+(p.dir=='S'?3:p.dir=='N'?-1:2))*W+p.x*2+(p.dir=='E'?5:p.dir=='W'?-1:2)]);
console.log(closed.map(p=>p.i+p.name).join(' '));fs.writeFileSync(__dirname+'/closed.json',JSON.stringify(closed.map(p=>p.i)))

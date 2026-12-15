for(let name of ['before','after']){
let a=require('fs').readFileSync('work/nav-speed/'+name+'.log','utf8'),sum=k=>[...a.matchAll(new RegExp(k+'=(\\d+)','g'))].reduce((a,b)=>a+Number(b[1]),0)
console.log(name,sum('dips'),sum('steps'),sum('wp'),a.match(/residual=0\.0 /g)?.length,a.match(/residual=(?!0\.0 ).*/g)?.slice(0,6))}

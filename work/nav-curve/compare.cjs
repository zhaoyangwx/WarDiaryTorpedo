const fs=require('fs')
for(let n of [0,1,2])for(let type of ['global','boat']){
let lines=dir=>fs.readFileSync('work/nav-'+dir+'/'+type+n,'utf8').split('\n').filter(l=>l.startsWith('residual=')&&!l.includes('residual=302.9')).map(l=>['residual','dips','steps'].map(k=>+l.match(new RegExp(k+'=([0-9.]+)'))[1]))
let a=lines('curve'),b=lines('bay'),sum=(arr,k)=>arr.reduce((t,x)=>t+x[k],0)
console.log(type,n,b.length,'fail',b.filter(x=>x[0]>0).length,'dips',sum(a,1),sum(b,1),'steps',sum(a,2),sum(b,2),'slower',b.filter((x,i)=>x[2]>a[i][2]+30).length)
}

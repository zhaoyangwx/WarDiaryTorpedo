let a=require('./fix.json').results,s=require('./finalscores.json');for(let f of [(p,i)=>s[i][2]>0,(p,i)=>s[i][3]>0,(p,i)=>s[i][4]<20,p=>p.cost>=30,p=>p.tiles.length===3,(p,i)=>s[i][1]>37]){let r=a.filter(f);console.log(r.length,r.slice(0,14).map(p=>p.i+' '+p.name).join(','))}
let m=require('./fix.mission.json');console.log(m.RegionalPlaces.length,require('./fix.places.json').length)

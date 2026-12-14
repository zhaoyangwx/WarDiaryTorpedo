const fs=require('fs'),D=__dirname+'/';
let src=fs.readFileSync(D+'result.cjs','utf8').replace('690 个码头 · 2 处合并保留地名','683 个码头 · 2 处合并 · 7 处内湖撤港，地名保留').replace('690 港','683 港').replace('<option>合并','<option>撤港</option><option>合并').replace("p.status=!p.tiles.length?", "p.status=[58,196,390,427,434,440,571].includes(p.i)?'撤港':!p.tiles.length?").replace("p.note=({'合并'", "if(p.status==='撤港'){p.tiles=[];p.dir=''}p.note=({'撤港':'已移除内湖码头和空袭区，保留地名。','合并'").replace("'岸形复核','合并','已修正'","'岸形复核','撤港','合并','已修正'").replace("r[1]!=='合并'","r[1]!=='撤港'&&r[1]!=='合并'");
fs.writeFileSync(D+'result2.cjs',src)

const fs=require('fs'),a=require('./done.json'),s=require('./finalscores.json'),closed=require('./closed.json'),d=__dirname+'/';
let rows=[['港口','状态','说明','原格','现左上格','朝向','素材 (*透明叠加)','内侧绿色像素','外侧绿色像素']];
let html='<meta charset=utf-8><title>全球海图 · 港口修正结果</title><style>body{max-width:1150px;background:#092331;color:#d8edf2;font:16px/1.65 system-ui;margin:4% auto}section{display:grid;grid-template-columns:40% 60%;border-top:1px solid #345869;padding:14px 0}img{width:100%;image-rendering:pixelated}strong{color:#ffd681}b{color:#77dec8}nav{position:sticky;top:0;background:#113949;padding:12px}input,select{padding:8px}h2{margin:4px 0}@media(max-width:800px){section{display:block}}</style><h1>全球海图　/　港口修正结果</h1><p>692 处原始点位 · 683 个码头 · 2 处合并 · 7 处内湖撤港，地名保留。左图为修正前，右图为修正后。星号表示透明叠加，坐标从零开始。按风险优先排列。</p><p>朝水侧检查覆盖东西向外半格 24 像素、南北向边缘 6 像素及外侧 5 像素。683 港均未检出绿色陆地。该色值检查不能排除沙滩、背岸衔接或通航问题。水域检查从港外中心半格沿四邻接水面搜索至大洋采样点，未计船宽。未开凿远离港口的海峡。小岛、窄湾与大幅修岸处单列供复核。</p><nav><select id=g><option value="">全部</option><option>水域隔断</option><option>岸形复核</option><option>撤港</option><option>合并</option><option>已修正</option></select> <input id=q placeholder="搜索港名或图号">　<span id=n></span>　　　　　　　　　修正前　　　　　　　　修正后</nav>';
for(let p of a){
p.status=[58,196,390,427,434,440,571].includes(p.i)?'撤港':!p.tiles.length?'合并':closed.includes(p.i)?'水域隔断':p.cost>=30?'岸形复核':'已修正';
if(p.status==='撤港'){p.tiles=[];p.dir=''}p.note=({'撤港':'已移除内湖码头和空袭区，保留地名。','合并':'保留地名，码头并入 '+(p.name==='Campana'?'Buenos Aires':'Goteborg'),'水域隔断':'港外水面未连至大洋，需另查水道。','岸形复核':p.back<5?'小岛岸段短，复核后沿贴岸。':'窄湾调整，复核后沿与两翼。'})[p.status]||'';
p.layout=p.tiles.length?Array.from({length:p.h},(_,j)=>[0,1].map(i=>{let t=p.tiles.find(t=>t.x===p.x+i&&t.y===p.y+j);return t?t.id+(t.overlay?'*':''):'—'}).join(' ')).join(' / '):'';
p.pos=p.tiles.length?[p.x,p.y].join():'';
p.face=({N:'北',E:'东',W:'西',S:'南'})[p.dir]||'';
rows.push([p.name,p.status,p.note,[p.ox,p.oy].join(),p.pos,p.face,p.layout,...s[p.i].slice(2,4)])}
for(let k of ['水域隔断','岸形复核','撤港','合并','已修正'])for(let p of a.filter(p=>p.status===k)){
html+='<section data-kind="'+k+'"><div><b>#'+(p.i+1)+'　'+k+'</b><h2>'+p.name+'</h2>'+[p.ox,p.oy]+' → '+p.pos+'　'+p.face+'<br>'+p.layout+'<br><strong>'+p.note+'</strong></div><img loading=lazy src="data:image/png;base64,'+fs.readFileSync(d+'f'+p.i+'.png').toString('base64')+'"></section>'}
html+='<script>function filter(){let c=0;for(let e of document.querySelectorAll("section")){let v=(!g.value||g.value===e.dataset.kind)&&e.textContent.toLowerCase().includes(q.value.trim().toLowerCase());e.style.display=v?"":"none";if(v)c++}n.textContent=c+" 处"}g.onchange=q.oninput=filter;filter()</script>';
fs.writeFileSync(d+'result.html',html);
let issues=rows.filter(r=>r[1]!=='撤港'&&r[1]!=='合并'&&r[1]!=='已修正');
for(let [file,r] of [['issues',issues],['result',rows]])fs.writeFileSync(d+file+'.csv','\uFEFF'+r.map(row=>row.map(c=>'"'+c+'"').join(',')).join('\r\n'));
console.log(issues.length-1,issues.filter(row=>row[1]==='岸形复核').map(r=>r[0]));

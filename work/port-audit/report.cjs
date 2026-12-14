const fs=require('fs'),{results:a,records:r}=require('./data.json'),s=require('./scores.json'),b=fs.readFileSync('pc-port/content/regions/world.dat');
const W=4800,H=2400,n=W*H,q=new Int32Array(n),sea=new Uint8Array(n);
let h=0,t=0;
function add(i){if(sea[i])return;let x=i%W,y=i/W|0;if((b[5+(x>>1)*1201+(y>>1)]>>(6-2*(x&1)-4*(y&1))&3)==3)return;sea[i]=1;q[t++]=i}
for(let x of [300,1950,3350,4550])add(1200*W+x);
while(h<t){let i=q[h++];if(i%W)add(i-1);if(i%W<W-1)add(i+1);if(i>=W)add(i-W);if(i<n-W)add(i+W)}
const ships=new Set(require('../../pc-port/user-data/关卡/自由猎杀·全球海域.mission.json').Vessels.map(v=>[Math.floor(v.Position.X/24),Math.floor(v.Position.Y/24)].join()));
for(let [i,p] of a.entries()){
 const flags=[];let open=false;
 for(let {x,y} of p.tiles)for(let j=-1;j<=2;j++)for(let k=-1;k<=2;k++)if(sea[(2*y+j)*W+2*x+k])open=true;
 if(!open)flags.push('周围无连通外海，先查水域');
 if(p.tiles.some(c=>ships.has([c.x,c.y].join())))flags.push('船位同格，避开后再拼');
 if(p.category==='岸线复核')flags.push('岸形不合，试短排或修岸');
 if(s[67+i][1]>37)flags.push('检查水陆硬接缝');
 p.flags=flags.join(' · ');p.group=flags.length?'先复核':p.category;
}
let count=k=>Object.entries(Object.groupBy(a,k)).map(([k,v])=>k+' '+v.length).join('，');
console.log(t,count(p=>p.group),count(p=>p.flags),a[390].flags);
for(let [i,p] of a.entries())if(i>=66&&i<72)console.log(p.name,p.layout,p.group,p.flags);


const path=__dirname+'/';
const img=(k,i)=>fs.readFileSync(path+k+i+'.png').toString('base64');
const rows=a.map((p,i)=>[i+1,p.name,p.group,p.flags,p.ox,p.oy,p.id+'*',p.x,p.y,p.layout,p.example,p.error,p.distance,p.overlap?'是':'否',p.tiles.map(c=>c.x+','+c.y+'='+c.id+(c.overlay?'*':'')).join(' | ')]);
fs.writeFileSync(path+'ports.csv','\uFEFF'+[['编号','港口','建议','复核原因','原X','原Y','原图','候选左X','候选上Y','候选拼法','样板','地形差异%','中心移动格数','保留旧格','格坐标=素材 (*叠加)'],...rows].map(row=>row.map(c=>'"'+String(c).replaceAll('"','""')+'"').join(',')).join('\r\n'));
a.forEach((p,i)=>p.img=img('w',i));r.forEach((p,i)=>{p.img=img('r',i);p.group='区域样板'});
function ui(){
const el=id=>document.getElementById(id);let page=0;
function draw(){
let g=el('filter').value,k=el('search').value.trim().toLowerCase(),ref=g==='区域样板';
let list=(ref?r:a).filter(p=>(!g||g===p.group)&&[p.name,p.example,p.layout,p.flags].join(' ').toLowerCase().includes(k));
let max=Math.max(1,Math.ceil(list.length/12));page=Math.max(0,Math.min(max-1,page));
el('num').textContent=list.length+' 港 · '+(page+1)+' / '+max;
el('list').innerHTML=list.slice(page*12,page*12+12).map(p=>'<article><div><small>'+p.group+'　#'+((ref?r:a).indexOf(p)+1)+'</small><h2>'+p.name+'</h2><code>'+ (ref?p.old:p.id+'*')+' → '+p.layout+'</code><p>左上格 ('+(ref?[p.oldX,p.oldY]:[p.ox,p.oy])+') → ('+[p.x,p.y]+')</p>'+(ref?'附近深度变化 '+p.changes+' 个采样点'+(p.shifted?' · 已离开旧格':''):'参照 '+p.example+' · 岸形差异 '+p.error+'%<br>中心移动 '+p.distance+' 格 · '+(p.overlap?'覆盖原格':'离开原格')+'<br><strong>'+p.flags+'</strong>')+'</div><div><aside>'+(ref?'早期版本　　　　　　　区域现版':'全球现版　　　　　　　候选预览')+'</aside><img loading="lazy" src="data:image/png;base64,'+p.img+'"></div></article>').join('');
}
for(let id of ['filter','search'])el(id).oninput=()=>{page=0;draw()};
for(let id of ['prev','next'])el(id).onclick=()=>{page+=id==='next'?1:-1;draw();el('bar').scrollIntoView()};
draw()
}
fs.writeFileSync(path+'index.html',`<!doctype html><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>全球海图 · 港口拼图审计</title>
<style>body{background:#081d29;color:#daebef;font:16px/1.65 system-ui;margin:3% auto;width:94%;max-width:1200px}h1,h2{margin:6px 0}small,code,b,aside{color:#7fe2cc}strong{color:#ffbc83}article{display:grid;grid-template-columns:36% 64%;padding:20px 0;border-bottom:1px solid #365465}img{width:100%;image-rendering:pixelated}aside{text-align:center;word-spacing:6em;background:#163847}nav{position:sticky;top:0;background:#102f40;padding:12px}input,button,select{padding:8px;margin:3px;border:0;border-radius:4px;font-size:16px}details{padding:14px;background:#102f40}summary,button{cursor:pointer}@media(max-width:850px){article{display:block}}</style>
<small>WAR DIARY　 /　海图研究　 •　候选未应用</small><h1>全球港口与南海、爪哇海样板</h1>
<p>全球 759 港，按地点偏移 (+1727,+403) 排除区域 67 港。其余 692 港均为单块叠加。建议先看 168 个复核项，再逐批验收 416 个原格扩拼与 108 个移位重组候选。通过筛查不代表画面已获确认。</p>
<details open><summary>如何选图和落位</summary>
<p>区域现版有单格 1、双格 24、三格 20、四格 22。早期 50 个单格中，49 个已扩拼，9 个连原格都不再占用。先沿岸找合适的岸段，再选开口和尺寸。地名点不必压在码头中心。台中、Wyndham 可在“区域样板”内搜索对照。</p>
<b>海在南</b>　386 387，参照 Singapore。<b>海在北</b>　393 390 或 388 389，参照 Darwin、Kuching。<br>
<b>海在东</b>　386 387 / 388 389，参照仰光港。<b>海在西</b>　392 391 / 393 390，参照麦都港。<br>
<b>斜岸和岬角</b>　Kemaman 缺右下，Galle 缺左下，Trincomalee 缺右上。缺角留给自然岸线。棉兰港用 388 390 混拼。小岛先试两格，空间不足参考台北保留单格。<p>斜杠分行，— 留空，* 为 OverlayOnly。普通格整体替换，适合遮住穿入港池的沙滩，边缘需接上陆地。叠加格保留底图，适合外缘过渡，须看有无沙线穿池、草角外露。先平移再减格，最后才微调地形。验收时检查后沿贴陆、港口朝水、两翼顺岸、入口通航及停船位置。</p></details>
<details><summary>筛查方法与限制</summary><p>左上角零基坐标，右、下为正。每格世界尺寸 24×24，绘制 24×18。以早期区域副本 work/southeast-double 为对照。区域深度变化统计现版左上格附近 12×12 个半格采样点，仅表示版本差异。</p>
<p>从 66 个多格实例中试拼。左上格各轴搜索 ±4 格，中心距旧中心 ≤3.65 格、距地点 ≤5.5 格。避让现有装饰、已选组合及原区域。11×11 半格水陆差异按距离加权，与外缘水陆差异各占一半，再惩罚远移。按文件顺序择优，未更改地形。差异超过 15% 或岸水支撑不足时复核。</p>
<p>另标记关卡船只初始中心同格、附近半格水面未四向连至大洋样点、截图中码头格边绿蓝突变超过区域样本最大值 37 像素。含邻港，可能误报。连通只用于初筛，内湖港可保留，未模拟船宽和动态航线。复核项右图是问题演示，应先解决橙色提示。</p>
<p>图片调用 PC 版 OriginalArt.RenderMapTile，左右为相同位置 9×9 格，右图包含邻港候选。Direct2D 的 BuildChunkPixels 跳过叠加格，建议先统一叠加合成再做双引擎比对。落地后同步关卡 RegionalPlaces，另查船位及航线。</p></details>
<nav id=bar><select id=filter><option value="">全球新增</option><option>先复核</option><option>移位重组</option><option>原格扩拼</option><option>区域样板</option></select><input id=search placeholder="港名、样板、图号、原因"><button id=prev>上一页</button><button id=next>下一页</button> <span id=num></span></nav><main id=list></main>
<script>const a=${JSON.stringify(a)},r=${JSON.stringify(r)};(${ui.toString()})();</script>`);

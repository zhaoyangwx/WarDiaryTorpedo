const fs=require('fs'),assert=require('assert');
for(let file of ['pc-port/content/regions/bay-andaman-malacca.places.json','pc-port/user-data/海图/bay-andaman-malacca.chart']){
let s=fs.readFileSync(file,'utf8'),j=JSON.parse(s),p=j.Places||j;
let t=p.filter(x=>x.Name==='自定义码头');assert(t.length===1&&t[0].TileSprite===389&&t[0].Position.X===360&&t[0].Position.Y===2160);
t[0].Name='Trincomalee';let next=s.replace(/"Name":\s*"[^"]+"/g,v=>JSON.parse(v.slice(v.indexOf(':')+1))==='自定义码头'?v.replace(/"[^"]+"$/,'"Trincomalee"'):v);assert.deepStrictEqual(JSON.parse(next),j);fs.writeFileSync(file,next)}
function update(path,a,b){let s=fs.readFileSync(path,'utf8');assert(s.includes(a));fs.writeFileSync(path,s.replace(a,b.replaceAll('\n',s.includes('\r\n')?'\r\n':'\n')))}
update('pc-port/scripts/create-regional-map.cjs',"['Trincomalee', { column: 14, row: 89, tiles: yangonTiles }]","['Trincomalee', { column: 14, row: 89, tiles: [[386, null], yangonTiles[1]] }]");
let f='pc-port/tests/Torpedo.Checks/CampaignChecks.cs';
update(f,'geographicTiles.Count(p => p.Name == "Trincomalee" && p.TileSprite is >= 386 and <= 389 && !p.MirrorX) != 4 ||',`!geographicTiles.Where(p => p.Name == "Trincomalee").OrderBy(p => p.TileSprite)
                .Select(p => (p.TileSprite, p.Position, p.MirrorX))
                .SequenceEqual([(386, new WorldPoint(14 * 24, 89 * 24), false),
                    (388, new WorldPoint(14 * 24, 90 * 24), false),
                    (389, new WorldPoint(15 * 24, 90 * 24), false)]) ||`);
update(f,'tiles.GetValueOrDefault(new(14 * 24, 89 * 24)) != 386 ||','tiles.ContainsKey(new(15 * 24, 89 * 24)) ||');

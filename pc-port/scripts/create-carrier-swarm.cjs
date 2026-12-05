// Generate data only. Does not launch the game or modify original assets.
const fs = require('fs'), path = require('path');
const port = path.resolve(__dirname, '..');
const read = file => fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, '')) : {};
const saved = read(path.join(port, 'user-data', '航行存档.json'));
const preferences = read(path.join(port, 'user-data', '设置.json'));
const map = fs.readFileSync(path.join(port, 'content', 'original', 'be.dat'));
const rows = map.readUInt16BE(1), width = (map[0] - 1) * 24, height = (rows - 1) * 24;
function depth(x, y) {
    if (x < 0 || y < 0 || x >= width || y >= height) return 3;
    const sx = Math.floor((x + 6) / 12), sy = Math.floor((y + 6) / 12);
    return map[3 + Math.floor(sx / 2) * rows + Math.floor(sy / 2)] >> (6 - sy % 2 * 4 - sx % 2 * 2) & 3;
}
const point = (X, Y) => ({ X, Y });
// Decode the original free-hunt template, preserving authored coordinates,
// route indices, event links and supply ships before appending new fleets.
function originalFreeHunt(realistic) {
    const b = fs.readFileSync(path.join(port, 'content', 'original', 'Mission x')); let p = 0;
    const u = () => b[p++], s = () => { const n = u(); return n > 127 ? n - 256 : n; };
    const start = point(u() * 12, u() * 12), routes = [], vessels = [], events = [];
    for (let count = u(); count > 0; count--) {
        const size = u(); let x = u() * 12, y = u() * 12; const route = [point(x,y)];
        for (let i = 1; i < size; i++) { x += s() * 12; y += s() * 12; route.push(point(x,y)); } routes.push(route);
    }
    const health = [6,8,14,2,10,30,3,7,11], types = [0,1,2,3,4,5,6,7,8,3,4,5,6,7,8];
    for (let count = u(), id = 1; count > 0; count--, id++) {
        const Position = point(u()*12, u()*12), Type = u(), Objective = u(), ev = s(), Active = u() !== 1;
        let hp = Math.trunc(health[types[Type]] * u() / 100); if (!realistic) hp = Math.trunc(hp * 133 / 100);
        const formation = u(), Heading = u()*45%360, Route = s(), RouteFlags = Route < 0 ? 0 : u(), Waypoint = Route < 0 ? 0 : u();
        vessels.push({ Id:id, Type, Position, Objective, EventId: ev < 0 ? -1 : ev+2, Active, Health:hp,
            Formation:formation < 3 ? formation : formation-1, Heading, Route, RouteSource:0, RouteFlags, RouteSpeed:2, Waypoint,
            Behavior:Route>=0?2:formation!==0?4:1, Anchored:Route<0&&formation===0 });
    }
    for (let count = u(), id = 2; count > 0; count--, id++) {
        const Position = point(u()*12,u()*12), Active = u()!==1, Flags = u(), Type = u(), Shape = u();
        const radius = () => { const n=u()*12; return n || (Type===2?12:6); };
        const Width=radius(), Height=Shape===0?Width:radius(), Links=[];
        for (let group=0;group<3;group++) { const ids=[]; for(let n=u();n>0;n--)ids.push(u()+2); Links.push(ids); }
        const Parameters=[], take=()=>{const n=u();Parameters.push(n);return n;};
        if(Type===2) { const kind=take(); if(kind===1||kind===3)take();else if(kind===2){take();take();}take(); }
        else for(let n=({1:1,4:1,5:3,6:3,7:1,9:1,10:2,13:1,14:1,16:1})[Type]||0;n>0;n--)take();
        events.push({Id:id,Exists:true,Enabled:Active,ShipOffset:1,Counter:Type===13?Parameters[0]:0,Links,
            Definition:{Position,Active,Flags,Type,Shape,Width,Height,Links:Links.map(ids=>ids.map(id=>id-2)),Parameters}});
    }
    if(p!==b.length)throw Error('Original free-hunt resource not fully decoded');
    for(const e of events.filter(e=>e.Definition.Type===1)) {
        const id=Array.from({length:28},(_,i)=>i+1).find(id=>vessels.every(v=>v.Id!==id));
        if(id)vessels.push({Id:id,Type:14,Position:e.Definition.Position,Health:6,Active:true,Route:-1,RouteSource:0});
    }
    return {start,routes,vessels,events};
}
const sines = []; let velocity = 20520, position = 0;
for (let i = 0; i < 360; i++) { const value = Math.trunc(position / 57); position += Math.trunc((velocity -= value) / 57); sines.push(value); }
const direction = angle => { angle = (angle % 360 + 360) % 360; return point(sines[(angle + 90) % 360] / 360, sines[angle] / 360); };
const name = '航母群·无尽海战';
const briefing = '原版自由猎杀 + 航母编队：保留原出航位置、所有原港口船只/巡逻航线、固定雷区、补给点、返航区域、普通随机增援及无线电任务。\n在此基础上额外增加 8 支航母编队，共 56 艘（16 航母、16 巡洋舰、24 驱逐舰）。\n每 45 秒独立尝试增加 1 支 7 艘航母编队，8 条新增航线轮换；无总波数限制。存活敌舰达到 112 艘时等待空位，入口被占用时延后重试；不卸载存活敌舰。\n航母按现有原版 AI 发现、开炮及出动战机；普通自由猎杀元素继续按原条件执行。\n潜艇参数、射击模式及作弊开关沿用生成时本机设置。';
const realistic = preferences.ManualAim ?? saved.Realistic ?? false;
const original = originalFreeHunt(realistic);
const submarine = saved.Submarine ?? { MaximumSpeed: 15, TurnRate: 120, MaximumHealth: 6 };
const player = { Id: 0, Type: saved.Vessels?.[0]?.Type ?? 0, Position: original.start, Heading: 45,
    Health: submarine.MaximumHealth ?? 6, Route: -1, RouteSource: 0, Active: true, EventId: -1, Behavior: 0 };
const vessels = [player, ...original.vessels], routes = [...original.routes], addedRoutes = [];
let id = 100;
for (const y of [600, 900, 1200, 1500]) for (const x of [480, 720]) {
    const route = [point(x + 48, y), point(x + 48, y + 72), point(x - 48, y + 72), point(x - 48, y - 72), point(x + 48, y - 72)];
    const routeId = routes.length; routes.push(route); addedRoutes.push(routeId); const leader = id;
    for (let i = 0; i < 7; i++) {
        const rank = Math.floor((i + 1) / 2), behind = direction(270), flank = direction(i % 2 === 1 ? 225 : 315);
        const p = i === 0 ? route[0] : point(route[0].X + behind.X * rank * 35 + flank.X * 35, route[0].Y + behind.Y * rank * 35 + flank.Y * 35);
        if (depth(p.X, p.Y) === 3) throw Error('Spawn on land: ' + JSON.stringify(p));
        vessels.push({ Id: id++, Type: i < 2 ? 5 : i < 4 ? 4 : 3, Position: p, Heading: 90,
            Health: i < 2 ? 30 : i < 4 ? 10 : 2, Route: i === 0 ? routeId : -1, RouteSource: 0,
            Active: true, EventId: -1, Objective: 0, Behavior: i === 0 ? 2 : 4, Dynamic: true, CustomFleetMember: true,
            Waypoint: i === 0 ? 1 : 0, RouteFlags: 1, Formation: i === 0 ? 1 : (rank << 2) | (i % 2 === 1 ? 2 : 3),
            FormationCruiseSpeed: 12, EscortLeaderId: i === 0 ? -1 : leader });
    }
    // Ensure the authored patrol corridor does not cross land.
    for (let i = 0; i < route.length; i++) {
        const a = route[i], b = route[(i + 1) % route.length];
        for (let step = 0; step <= 40; step++) if (depth(a.X + (b.X-a.X)*step/40, a.Y+(b.Y-a.Y)*step/40) === 3) throw Error('Route crosses land');
    }
}
function event(Id, Type, Position, Shape, Width, Height, Parameters, Flags = 1, CustomText = '') {
    return { Id, Enabled: true, Exists: true, ShipOffset: 0, Counter: 0, TriggerCount: 0, Cooldown: 0,
        Definition: { Position, Active: true, Flags, Type, Shape, Width, Height, Links: [[],[],[]], Parameters }, Links: [[],[],[]], CustomText };
}
const welcome = event(51, 5, player.Position, 1, 12, 12, [0,0,1], 8, '原版自由猎杀 + 航母编队开始！\n原港口、雷区、补给、增援和无线电任务均保留，额外航母编队每 45 秒尝试刷新。');
welcome.Links[0] = [51];
const events = [...original.events, welcome];
const automatic = saved.AutomaticTubes ?? { Front: 6, Rear: 0 }, manual = saved.ManualTubes ?? { Front: 4, Rear: 0 };
const state = { Version: 4, MissionIndex: 0, CustomMissionName: name, CustomBriefing: briefing,
    CustomObjectiveText: '原版自由猎杀 + 无限航母增援；原补给、雷区、无线电任务和普通增援保持有效。',
    CustomRoutes: { 0: routes }, CustomFleetWaves: { Enabled: true, Interval: 45, Remaining: 45, MaxActiveShips: 112,
        Carriers: 2, Cruisers: 2, Destroyers: 3, RouteSource: 0, Routes: addedRoutes, NextRoute: 0, SpawnedGroups: 8 },
    Vessels: vessels, Events: events, Submarine: submarine, AutomaticTubes: automatic, ManualTubes: manual,
    Ammunition: (realistic?manual:automatic).Front, RearAmmunition: (realistic?manual:automatic).Rear, Realistic: realistic, NavigationMode: preferences.NavigationMode ?? 1, NoticeMode: preferences.NoticeMode ?? 1,
    GodMode: preferences.GodMode ?? saved.GodMode ?? false, BoatId: saved.BoatId ?? 'original-0', BoatName: saved.BoatName ?? '',
    Depth: 0, Throttle: 0, Paused: false, InBattle: false, AutoFastForward: preferences.AutoFast ?? true, MusicEnabled: preferences.Music ?? true,
    MusicVolume: preferences.Volume ?? 60, SystemMidi: preferences.SystemMidi ?? true,
    ReinforcementClock: 5, RadioTaskClock: 15, ShowDetectionRanges: false, ShowEventBoundaries: false };
const output = path.join(port, 'user-data', '关卡', name + '.mission.json');
fs.mkdirSync(path.dirname(output), { recursive: true });
if (fs.existsSync(output)) {
    if(!process.argv.includes('--replace'))throw Error('Refusing to overwrite existing custom mission: ' + output);
    const backup=path.join(port,'..','work','custom-mission-backups', Date.now()+'-'+path.basename(output));
    fs.mkdirSync(path.dirname(backup),{recursive:true});fs.copyFileSync(output,backup);console.log('Backup: '+backup);
}
fs.writeFileSync(output, JSON.stringify(state, null, 2) + '\n', 'utf8');
console.log(output); console.log('Original free-hunt preserved; start '+JSON.stringify(original.start)+'; '+original.vessels.length+' original vessels, '+original.events.length+' original events, '+original.routes.length+' original routes; plus 56 ships / 16 carriers.');

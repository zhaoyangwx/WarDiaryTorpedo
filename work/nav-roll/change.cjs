const fs=require('fs')
for(let n of ['Navigation','NavigationGate']){
let f='pc-port/src/Torpedo.Core/'+n+'.cs',s=fs.readFileSync(f,'utf8')
if(n=='Navigation')s=s.replace('        double heading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));',`        if (gate && HullHalfLength(Player) > 6)
        {
            var axis = PreciseDirection(PreciseBearing(waypoint, Map.Nearest(waypoint, route[1])));
            var staging = new WorldPoint(Map.NormalizeX(waypoint.X - axis.X * 3.8), waypoint.Y - axis.Y * 3.8);
            if (NavigationLineClear(Map, Player.Position, staging, Passable))
            {
                waypoint = staging;
                distance = Map.Distance(Player.Position, staging);
            }
        }
        double heading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));`).replace('gate && distance <= braking + 3.5','gate && distance <= braking + (HullHalfLength(Player) > 6 ? .5 : 3.5)').replace('approach > 4 || speed','approach > 4.5 || speed')
else s=s.replace('turn.Gear;', 'turn.Gear == 0 ? (speed > 1 ? 0 : 1) : turn.Gear;').replace('gear > 0','gear >= 0').replace('double target = cruise.Speed * gear / 4;', 'double target = gear == 0 ? 1 : cruise.Speed * gear / 4;')
fs.writeFileSync(f,s)}

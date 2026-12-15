const fs=require('fs')
let p='pc-port/src/Torpedo.Core/NavigationTraffic.cs',s=fs.readFileSync(p,'utf8').replaceAll('\r','')
let a=s.indexOf('            if (ship.Speed > .01)'),b=s.indexOf('            WorldPoint? detour',a)
s=s.slice(0,a)+`            bool moving = ship.Speed > .01;
            if (moving)
            {
                var v = Direction(ship.Heading);
                double horizon = Math.Min(look / Math.Max(1, speed), speed / cruise.Acceleration + 2);
                double vx = v.X * ship.Speed * LegacySpeedScale - d.X * speed;
                double vy = v.Y * ship.Speed * LegacySpeedScale - d.Y * speed;
                double closing = (a.X - p.X) * vx + (a.Y - p.Y) * vy;
                if (closing <= 0) continue;
                double time = Math.Min(horizon, closing / (vx * vx + vy * vy));
                var separation = new WorldPoint(p.X + vx * time, p.Y + vy * time);
                if (a.Distance(separation) >= clearance) continue;
                // Yield across traffic. For opposing courses, stopping would
                // leave us in the other ship's path, so pass to one side.
                if (v.X * d.X + v.Y * d.Y > -.8) return true;
                p = new(p.X + v.X * ship.Speed * LegacySpeedScale * time,
                    p.Y + v.Y * ship.Speed * LegacySpeedScale * time);
            }
            else if (DistanceToSegment(p, a, b) >= clearance) continue;
`+s.slice(b)
s=s.replace('clearance + Math.Max(8, cruise.Radius)','clearance + Math.Max(moving ? clearance : 8, cruise.Radius)')
s=s.replace('if (along <= braking + clearance + 4) return true;',`if (moving || along <= braking + clearance + 4)
            {
                if (!moving && route.Count == 1 && p.Distance(b) < clearance && speed < .1)
                {
                    CancelNavigation();
                    State.TargetHeading = null;
                    Tell("目标位置有船停泊，已在附近停车。");
                }
                return true;
            }`)
fs.writeFileSync(p,s)
p='pc-port/tests/Torpedo.Checks/Program.cs'
s=fs.readFileSync(p,'utf8')
s=s.replace('    var voyage = new Simulation(content);',`    station.Position = new(390, 600);
    station.Heading = 180;
    traffic.Step(.01);
    Assert(traffic.State.NavigationPath.Count > 1, "迎面来船应提前侧向绕行");
    var voyage = new Simulation(content);`)
fs.writeFileSync(p,s)

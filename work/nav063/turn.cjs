const fs=require('fs')
function patch(p,fn){let s=fs.readFileSync(p,'utf8');fs.writeFileSync(p,fn(s.replaceAll('\r','')).replaceAll('\n',s.includes('\r\n')?'\r\n':'\n'))}
patch('pc-port/src/Torpedo.Core/Navigation.cs',s=>s.replace(/        var waypoint = State.NavigationPath\[0\];[^]*?    private void CancelNavigation/, `        // Slow down for a bend but keep moving. Only the final waypoint orders a stop.
        while (State.NavigationPath.Count > 1 && Map.Distance(Player.Position, State.NavigationPath[0]) < 1.5)
            State.NavigationPath.RemoveAt(0);
        var waypoint = State.NavigationPath[0];
        double distance = Map.Distance(Player.Position, waypoint);
        bool last = State.NavigationPath.Count == 1;
        if (last && distance < State.Submarine.ArrivalRadius)
        {
            State.Throttle = 0; State.TargetHeading = null;
            if (Player.Speed >= .5) return;
            Player.Position = waypoint; Player.Speed = 0;
            CancelNavigation(); Tell("已到达目标位置，停车。"); return;
        }
        State.TargetHeading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));
        double error = Math.Abs(SignedAngle(State.TargetHeading.Value - Player.Heading));
        double speed = Player.Speed * LegacySpeedScale, acceleration = State.Submarine.Acceleration * LegacySpeedScale;
        double braking = speed * speed / (2 * acceleration);
        double remaining = distance - (last ? State.Submarine.ArrivalRadius : 1.5);
        if (error > 20 || last && remaining < braking) State.Throttle = 0;
        else if (!last && remaining < braking + 6)
            State.Throttle = speed > 3 && remaining < braking ? 0 : 1;
        else State.Throttle = error > 8 ? 1 : 4;
    }
    private void CancelNavigation`))
patch('pc-port/tests/Torpedo.Checks/Program.cs',s=>s.replace('    finally { File.Delete(wrapSave); }',`    finally { File.Delete(wrapSave); }

    voyage.State.Events.Clear();
    voyage.State.Depth = Depth.Surface;
    voyage.Player.Position = new(120, 300);
    voyage.Player.Speed = 0;
    for (int y = 20; y <= 30; y++) voyage.Map.PaintDepth(0, y, 3);
    var beyond = new WorldPoint(voyage.Map.Width - 120, 300);
    Assert(voyage.NavigateTo(beyond, background: true) && voyage.PlanningCourse, "跨界绕岛异步规划");
    Assert(voyage.NavigateTo(new(240, 300), background: true) && !voyage.PlanningCourse, "新目标取消旧规划");
    Assert(voyage.NavigateTo(beyond, background: true), "重新规划绕岛航路");
    for (int i = 0; i < 2000 && voyage.PlanningCourse; i++) { Thread.Sleep(1); voyage.Step(.01); }
    Assert(voyage.State.NavigationPath.Count > 1 && voyage.RemainingCourseDistance is > 240 and < 400, "向西跨界绕岛航程");
    for (int i = 0; i < 1500 && voyage.State.NavigationTarget != null; i++) voyage.Step(.05);
    Assert(voyage.Player.Position == beyond && voyage.Player.Speed == 0, "绕岛后跨界到达");
    voyage.StartRegion(LegacyMap.CreateBlank(401, 401), "长航线检查", true);
    voyage.State.Depth = Depth.Surface;
    voyage.Player.Position = new(120, 4200);
    for (int y = 0; y < 640; y++) voyage.Map.PaintDepth(0, y, 3);
    Assert(voyage.NavigateTo(new(voyage.Map.Width - 120, 4200)) &&
        voyage.RemainingCourseDistance is > 6900 and < 8000, "大范围绕行跨界不能被旧搜索上限截断");`))

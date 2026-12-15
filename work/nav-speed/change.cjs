const fs=require('fs'),p='pc-port/src/Torpedo.Core/Navigation.cs'
const s=fs.readFileSync(p,'utf8')
fs.writeFileSync('work/nav-speed/base.txt',s)
const out=s.replaceAll('\r','').replace('            smooth.Add(path[low]);',`            // Visibility need not be monotone around islands. Remove a bend if the
            // newly discovered point is reachable directly from its predecessor.
            while (smooth.Count > 0 && NavigationLineClear(map,
                smooth.Count == 1 ? origin : smooth[^2], path[low], passable))
                smooth.RemoveAt(smooth.Count - 1);
            smooth.Add(path[low]);`).replace(/        \/\/ Slow down for a bend[^]*?    private void CancelNavigation/, `        var path = State.NavigationPath;
        while (path.Count > 1 && Map.Distance(Player.Position, path[0]) < 1.5)
            path.RemoveAt(0);
        var waypoint = path[0];
        double distance = Map.Distance(Player.Position, waypoint);
        bool last = path.Count == 1;
        if (last && distance < State.Submarine.ArrivalRadius)
        {
            State.Throttle = 0; State.TargetHeading = null;
            if (Player.Speed >= .5) return;
            Player.Position = waypoint; Player.Speed = 0;
            CancelNavigation(); Tell("已到达目标位置，停车。"); return;
        }
        double heading = PreciseBearing(Player.Position, Map.Nearest(Player.Position, waypoint));
        State.TargetHeading = heading;
        double error = Math.Abs(SignedAngle(heading - Player.Heading));
        double speed = Player.Speed * LegacySpeedScale, acceleration = State.Submarine.Acceleration * LegacySpeedScale;
        double braking = speed * speed / (2 * acceleration);
        // A shallow turn at cruising speed should not drop out of fast-forward.
        // R * (1 - cos(angle)) estimates lateral travel during the turn.
        double radiansPerSecond = State.Submarine.TurnRate * LegacySpeedScale * Math.PI / 180;
        double TurnSpeed(double angle) => 2.5 * radiansPerSecond /
            Math.Max(.000001, 1 - Math.Cos(angle * Math.PI / 180));
        if (last && distance < braking + State.Submarine.ArrivalRadius)
        {
            State.Throttle = 0;
            return;
        }
        double limit = TurnSpeed(error);
        if (!last && distance < braking + 8)
        {
            double exit = PreciseBearing(waypoint, Map.Nearest(waypoint, path[1]));
            double bendSpeed = TurnSpeed(SignedAngle(exit - heading));
            limit = Math.Min(limit, Math.Sqrt(bendSpeed * bendSpeed + 2 * acceleration * Math.Max(0, distance - 2)));
        }
        if (speed > limit || error > 60) State.Throttle = 0;
        else State.Throttle = error > 20 && speed < 3 ? 1 : 4;
    }
    private void CancelNavigation`)
fs.writeFileSync(p,s.includes('\r\n')?out.replaceAll('\n','\r\n'):out)

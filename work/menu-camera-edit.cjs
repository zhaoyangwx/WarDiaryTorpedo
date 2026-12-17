const fs=require("fs");
function edit(file, fn){
const path='pc-port/'+file+'.cs',src=fs.readFileSync(path,'utf8'),s=src.replaceAll('\r',''),out=fn(s);
if(out===s)throw Error(path);
fs.writeFileSync(path,src.includes('\r\n')?out.replaceAll('\n','\r\n'):out);
}
for(let name of ['SeaCanvas','Direct2DSeaCanvas'])edit('src/Torpedo.Desktop/'+name,s=>s.replace(/        if \(state\.EncounterFlashSeconds[^]*?\n        \}\n/,''));
edit('src/Torpedo.Core/LegacyCamera',s=>s.slice(0,s.indexOf('    private void UpdateOriginalCamera'))+`    // a.N() selects the closest ship before a.z() tests its projected midpoint.
    // The port photograph events only advance the objective, even at an empty dock.
    internal WorldPoint OriginalFollowTarget()
    {
        var player = Player.Position;
        int px = (int)player.X, py = (int)player.Y;
        int dx = 0, dy = 0;
        double best = double.PositiveInfinity;
        for (int i = 1; i < State.Vessels.Count; i++)
        {
            var v = State.Vessels[i];
            if (!v.Active || v.Friendly || v.Health <= 0) continue;
            int x = (int)Map.DeltaX((int)v.Position.X - px), y = (int)v.Position.Y - py;
            double distance = (double)x * x + (double)y * y;
            if (distance >= best) continue;
            best = distance;
            dx = x; dy = y;
        }
        int halfX = dx >> 1, projectedY = (3 * dy) >> 3;
        if ((double)halfX * halfX + (double)projectedY * projectedY >= 44 * 44) return player;
        return new(player.X + halfX, player.Y + (dy >> 1));
    }

    private void UpdateOriginalCamera(double dt)
    {
        var target = OriginalFollowTarget();
`+s.slice(s.indexOf('        var center = OriginalReferenceCenter;')));
edit('src/Torpedo.Core/Simulation',s=>s.slice(0,s.indexOf('        var player = Player.Position;',s.indexOf('public WorldPoint FollowTarget')))+`        var target = game.OriginalFollowTarget();
        var player = game.Player.Position;
        // A very small, magnified PC viewport must still keep the player in frame.
        if (Width > 0 && Height > 0 &&
            (Math.Abs(target.X - player.X) * Zoom >= Width / 2 ||
             Math.Abs(target.Y - player.Y) * Zoom * .75 >= Height / 2)) return player;
        return target;
    }
`+s.slice(s.indexOf('    public void UpdateFollow(')));
edit('tests/Torpedo.Checks/MigrationChecks',s=>s.replace('        var midpoint = camera.FollowTarget(game);',`        var photos = new Simulation(content);
        photos.Start(3, false);
        foreach (var dock in new[] { new WorldPoint(852, 144), new WorldPoint(1104, 1068) })
        {
            var ship = photos.State.Vessels.First(v => v.Anchored && v.Position == dock);
            photos.Player.Position = new(dock.X - 60, dock.Y);
            var expected = new WorldPoint(dock.X - 30, dock.Y);
            Check(camera.FollowTarget(photos) == expected, "拍摄任务应向最近的停泊船偏移");
            foreach (var ev in photos.State.Events) ev.Enabled = false;
            Check(camera.FollowTarget(photos) == expected, "拍摄事件关闭不应改变取景");
            ship.Active = false;
            Check(camera.FollowTarget(photos) != expected, "停泊船消失后不应继续锁定原泊位");
        }
        enemy.Position = new(water.X + 88, water.Y);
        Check(camera.FollowTarget(game) == water, "放大视野不能扩大原版取景阈值");
        enemy.Position = new(water.X + 60, water.Y);
        var midpoint = camera.FollowTarget(game);`));

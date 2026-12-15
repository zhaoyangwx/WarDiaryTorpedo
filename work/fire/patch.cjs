const fs=require('fs')
let s,path,cr
function open(n){path='pc-port/'+n+'.cs';s=fs.readFileSync(path,'utf8');cr=s.includes('\r\n');s=s.replaceAll('\r','')}
function save(){fs.writeFileSync(path,cr?s.replaceAll('\n','\r\n'):s)}
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,()=>b)}
function part(a,b){return s.slice(s.indexOf(a),s.indexOf(b,s.indexOf(a)))}
for(let n of ['Preferences','MissionRestart','Simulation']){
open('src/Torpedo.Core/'+n)
if(n!='MissionRestart')sub('public bool GodMode { get; set; }','public bool GodMode { get; set; }\n    public bool FireProtection { get; set; }')
if(n=='MissionRestart')sub('State.GodMode = previous.GodMode;', 'State.GodMode = previous.GodMode; State.FireProtection = previous.FireProtection;')
if(n=='Preferences'){
sub('State.GodMode = p.GodMode;', 'State.GodMode = p.GodMode; State.FireProtection = p.FireProtection;')
sub('GodMode = State.GodMode,','GodMode = State.GodMode, FireProtection = State.FireProtection,')}
if(n!='Simulation')save()
}
sub('EventOverlay, HudOverlay }','EventOverlay, HudOverlay, FireProtection }')
sub('GodMode = prior.GodMode,','GodMode = prior.GodMode, FireProtection = prior.FireProtection,')
sub('            case CommandKind.GodMode:', `            case CommandKind.FireProtection:
                State.FireProtection = !State.FireProtection;
                Tell("开火保护：" + (State.FireProtection ? "开" : "关")); return true;
            case CommandKind.GodMode:`)
let slab=part('            double a0 = rx','            var hitPos')
sub(slab,`            if (!SpriteOverlapTime(rx, ry, rvx, rvy, td, normal, half, beam, torpedo.Life, out double uMin)) continue;

`)
sub('        static bool ClipSlab',`    }

    private static bool SpriteOverlapTime(double rx, double ry, double rvx, double rvy, WorldPoint td,
        WorldPoint normal, double half, double beam, double life, out double uMin)
    {
`+slab.replaceAll(/^    /gm,'').replace('double uMin = 0, uMax = torpedo.Life;', 'uMin = 0; double uMax = life;').replaceAll('continue;', 'return false;')+`        return true;

        static bool ClipSlab`)
sub('    private bool WillTorpedoesSink',`    // Preview only the first sprite contact at current game velocities. No simulation side effects.
    private bool FirstContactFriendly(Torpedo preview)
    {
        if (State.GodMode) return false;
        var d = PreciseDirection(preview.Heading);
        double vx = d.X * preview.Speed, vy = d.Y * preview.Speed;
        double first = preview.Life;
        Vessel? contact = null;
        foreach (var v in State.Vessels)
        {
            if (v.Id == preview.ShooterId || !v.Active || v.Health <= 0) continue;
            var axis = Direction(v.Heading);
            double speed = v.Speed * LegacySpeedScale;
            double rx = Map.DeltaX(preview.Position.X - v.Position.X), ry = preview.Position.Y - v.Position.Y;
            double dx = vx - axis.X * speed, dy = vy - axis.Y * speed;
            double half = HullHalfLength(v), beam = Content.Sprites[4].Height;
            if (Math.Abs(ry) > Math.Abs(dy) * first + half + beam) continue;
            int copies = Map.WrapX ? (int)Math.Floor((Math.Abs(rx) + Math.Abs(dx) * first + half + beam) / Map.Width) : 0;
            for (int i = -copies; i <= copies; i++)
            {
                if (!SpriteOverlapTime(rx + i * Map.Width, ry, dx, dy, axis, Direction(v.Heading + 90),
                    half, beam, first, out double time) || contact != null && time >= first) continue;
                first = time;
                contact = v;
            }
        }
        if (contact?.Friendly != true) return false;
        int steps = Math.Max(1, (int)Math.Ceiling(preview.Speed * first / 6));
        for (int i = 1; i < steps; i++)
        {
            double t = first * i / steps;
            var point = new WorldPoint(Map.NormalizeX(preview.Position.X + vx * t), preview.Position.Y + vy * t);
            if (!FinitePoint(point) || Map.DepthAt(point.X, point.Y) == 3) return false;
        }
        return true;
    }

    private bool WillTorpedoesSink`)
let a=part('                double projectileSpeed','                Tell(rear')
sub(a,'                State.Torpedoes.Add(preview);\n')
sub('                if (!State.GodMode) { if (rear)',a.replace('State.Torpedoes.Add(new Torpedo','var preview = new Torpedo').replace(' });',' };')+`                if (State.FireProtection && FirstContactFriendly(preview)) return Block("开火保护：可能命中友船。");
                if (!State.GodMode) { if (rear)`)
let fire=part('            case CommandKind.Fire:', '            default: return false;')
sub(fire,fire.replace('case CommandKind.Fire:',`case CommandKind.Fire:
                bool Block(string reason) { if (command.Value != -1) Tell(reason); return false; }`).replace(/\{ Tell\((.*)\); return false; \}/g,(m,x)=>x.includes('reason')?m:'return Block('+x+');').replace('                if (!State.Realistic && AutoTarget',`                if (State.FireProtection && !State.Realistic && !AimGuideVisible) return Block("开火保护：没有自动瞄准线。");
                if (!State.Realistic && AutoTarget`))
save()
open('src/Torpedo.Desktop/MainForm')
sub('private readonly Button terrain;', 'private readonly Button terrain;\n    private readonly Button fireProtection;')
sub('        AddCommand("补满鱼雷"',`        fireProtection = AddCommand("开火保护：关", () => Send(CommandKind.FireProtection));
        tips.SetToolTip(fireProtection, "预计会命中友船时禁止发射。自动模式还要求有瞄准线。");
        AddCommand("补满鱼雷"`)
sub('5/空格发射','按住 5/空格/回车连续发射')
sub('kind == CommandKind.GodMode &&', '(kind is CommandKind.GodMode or CommandKind.FireProtection) &&')
sub('        if (terrain.Text != nextTerrain) terrain.Text = nextTerrain;',`        if (terrain.Text != nextTerrain) terrain.Text = nextTerrain;
        string nextProtection = game.State.FireProtection ? "开火保护：开" : "开火保护：关";
        if (fireProtection.Text != nextProtection) fireProtection.Text = nextProtection;`)
sub('            game.AdvancePresentation(dt); game.Step(dt);',`            if (game.State.Notices.Count > 0 || game.State.Paused || InputHasFocus())
                pressed.RemoveWhere(IsFireKey);
            else if (game.State.ReloadSeconds <= 0 && pressed.Any(IsFireKey))
                game.Execute(new(CommandKind.Fire, -1));
            game.AdvancePresentation(dt); game.Step(dt);`)
sub('    private bool InputHasFocus()',`    private static bool IsFireKey(Keys key) => key is Keys.Space or Keys.Enter or Keys.D5 or Keys.NumPad5;
    private bool InputHasFocus()`)
sub('        if (game.State.Notices.Count > 0 && e.KeyCode',`        // Ignore OS auto-repeat, including across a notice or pause.
        if (IsFireKey(e.KeyCode) && fireKeysDown.Contains(e.KeyCode)) { e.SuppressKeyPress = true; return; }
        if (game.State.Notices.Count > 0 && e.KeyCode`)
sub('            Send(CommandKind.ConfirmNotice, e.KeyCode',`            if (IsFireKey(e.KeyCode)) fireKeysDown.Add(e.KeyCode);
            Send(CommandKind.ConfirmNotice, e.KeyCode`)
sub('        bool first = pressed.Add(e.KeyCode);','        if (IsFireKey(e.KeyCode)) fireKeysDown.Add(e.KeyCode);\n        bool first = pressed.Add(e.KeyCode);')
sub('    private readonly HashSet<Keys> pressed', '    private readonly HashSet<Keys> fireKeysDown = [];\n    private readonly HashSet<Keys> pressed')
sub('Deactivate += (_, _) => pressed.Clear();','Deactivate += (_, _) => { pressed.Clear(); fireKeysDown.Clear(); };')
sub('KeyUp += (_, e) => pressed.Remove(e.KeyCode);','KeyUp += (_, e) => { pressed.Remove(e.KeyCode); fireKeysDown.Remove(e.KeyCode); };')
save()
open('tests/Torpedo.Checks/MigrationChecks')
sub('        var game = Isolated();',`        var guard = Isolated();
        guard.Execute(new(CommandKind.SetAimMode, 0));
        guard.Execute(new(CommandKind.FireProtection));
        Check(!guard.AimGuideVisible && !guard.Execute(new(CommandKind.Fire)) && guard.State.ReloadSeconds == 0, "无准线保护");
        guard.Execute(new(CommandKind.GodMode));
        Check(!guard.Execute(new(CommandKind.Fire)), "无敌不能绕过无准线保护");
        guard.Execute(new(CommandKind.GodMode));
        guard.Execute(new(CommandKind.SetAimMode, 1));
        guard.State.AttackMode = true;
        guard.State.AimOffset = 0;
        var ally = new Vessel { Id = 1, Type = 10, Position = new(water.X + 85, water.Y), Health = 10 };
        guard.State.Vessels.Add(ally);
        int stock = guard.State.Ammunition;
        Check(!guard.Execute(new(CommandKind.Fire)) && guard.State.ReloadSeconds == 0 && guard.State.Ammunition == stock &&
            guard.State.Torpedoes.Count == 0 && guard.State.FireAnimationSeconds == 0, "友船保护不能触发发射副作用");
        guard.Execute(new(CommandKind.GodMode));
        Check(guard.Execute(new(CommandKind.Fire)), "无敌下友船不应阻挡");
        var game = Isolated();`)
save()


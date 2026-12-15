const fs=require('fs')
let s,path,cr
function open(n){path='pc-port/'+n+'.cs';s=fs.readFileSync(path,'utf8');cr=s.includes('\r\n');s=s.replaceAll('\r','')}
function save(){fs.writeFileSync(path,cr?s.replaceAll('\n','\r\n'):s)}
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,()=>b)}
function part(a,b){return s.slice(s.indexOf(a),s.indexOf(b,s.indexOf(a)))}

open('src/Torpedo.Core/Simulation')
sub('    public bool Execute(GameCommand command)',`    public bool Execute(GameCommand command) => Execute(command, false);
    public bool RepeatFire() => State.ReloadSeconds <= 0 && State.Notices.Count == 0 && Execute(new(CommandKind.Fire), true);

    private bool Execute(GameCommand command, bool repeating)`)
sub('if (command.Value != -1) Tell(reason);','if (!repeating) Tell(reason);')
sub('                return Block("当前速度','                    return Block("当前速度')
save()
open('src/Torpedo.Desktop/MainForm')
sub('game.Execute(new(CommandKind.Fire, -1));','game.RepeatFire();')
save()
open('tests/Torpedo.Checks/MigrationChecks')
sub('        guard.Execute(new(CommandKind.GodMode));\n        Check(guard.Execute',`        var settingsPath = Path.Combine(root, "work", "checks", "fire-settings.json");
        guard.SavePreferences(settingsPath);
        var restored = Isolated();
        restored.LoadPreferences(settingsPath);
        Check(restored.State.FireProtection, "开火保护设置未恢复");
        ally.Heading = 90;
        ally.Speed = guard.State.Submarine.ManualTorpedoSpeed / 2;
        ally.Position = new(water.X + 100, water.Y - (water.X + 100 - guard.LaunchPosition.X) / 2);
        int messages = guard.State.Log.Count;
        Check(!guard.RepeatFire() && guard.State.Log.Count == messages && guard.State.ReloadSeconds == 0, "连发未保护横穿友船");
        ally.Heading = 270;
        Check(guard.RepeatFire() && !guard.RepeatFire() && guard.State.Torpedoes.Count == 1, "友船驶离后未恢复连发或忽略冷却");
        guard.State.ReloadSeconds = 0;
        ally.Position = new(water.X + 85, water.Y);
        ally.Speed = 0;
        guard.Execute(new(CommandKind.GodMode));
        Check(guard.Execute`)
save()

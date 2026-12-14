using Torpedo.Core;
using System.Reflection;
string root=Environment.CurrentDirectory;
var content=new LegacyContent(Path.Combine(root,"pc-port/content/original"));
foreach(string mode in new[]{"both"}){
Console.WriteLine(mode);
void Run(Simulation g,double dt){
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var ships=(List<Vessel>)typeof(Simulation).GetField("activeAiShips",flags)!.GetValue(g)!;
var lookup=(Dictionary<int,Vessel>)typeof(Simulation).GetField("vesselById",flags)!.GetValue(g)!;
if(mode is "both" or "ships"){ships.Clear();ships.AddRange(g.State.Vessels.Where(v=>v.Id!=0&&v.Active&&v.Health>0));}
if(mode is "both" or "lookup"){lookup.Clear();foreach(var v in g.State.Vessels)lookup[v.Id]=v;}
if(mode=="step"&&dt>0)g.Step(dt);else g.UpdateMission(dt);
if(mode=="direct"||mode=="step")Console.WriteLine($"{g.State.MissionIndex}: active={ships.Count} ids={lookup.Count} fired={string.Join(",",g.State.Events.Where(e=>e.TriggerCount>0).Select(e=>e.Id))}");
}
var damage = typeof(Simulation).GetMethod("Damage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var failures = new List<string>();
        foreach (int index in Enumerable.Range(0,content.Missions.Count))
        {
            var game = new Simulation(content);
            game.Start(index, index == 1);
            game.State.NoticeMode = NoticeMode.Timed;
            int offset = 2 + (index >= 3 ? content.Missions[0].Events.Length : 0);
            Vessel Ship(int id) => game.State.Vessels.Where(v => v.Id != 0 && v.RouteSource == index && v.Id < 41)
                .OrderBy(v => v.Id).Skip(id).First();
            RuntimeEvent Event(int id) => game.State.Events.Single(e => e.Id == id + offset);
            void Visit(int id, Vessel? actor = null)
            {
                var ev = Event(id);
                At(ev, actor, ev.Definition.Position);
            }
            void At(RuntimeEvent ev, Vessel? actor, WorldPoint point)
            {
                (actor ?? game.Player).Position = point;
                int before = ev.TriggerCount;
                Run(game, .05);
                if (ev.TriggerCount == before) throw new Exception($"事件 #{ev.Id} 未触发 (启用={ev.Enabled})");
            }
            void Sink(Vessel target)
            {
                if (!target.Active || target.Health <= 0) throw new Exception($"目标 #{target.Id} 无法击沉");
                damage.Invoke(game, [target, target.Health + 1, true]);
            }
            try
            {
                switch (index)
                {
                    case 0: At(Event(0), null, Event(0).Definition.Position); break;
                    case 1: case 2: Visit(8); Sink(Ship(0)); break;
                    case 3: Visit(2); Visit(4); Visit(3); break;
                    case 4: Sink(Ship(1)); Sink(Ship(2)); break;
                    case 5:
                        Visit(0); Visit(3);
                        if (Event(6).TriggerCount != 1) throw new Exception("雷克斯号未收到第一段航行命令");
                        Visit(7, Ship(2));
                        At(Event(10), Ship(2), new(125.86328125, 7.2109375)); break;
                    case 6: Visit(1); Visit(14, Ship(6)); Visit(4); Sink(Ship(6)); Sink(Ship(0)); break;
                    case 7: Visit(12); Visit(9, Ship(0)); Visit(10, Ship(0)); Visit(3, Ship(0)); break;
                    case 8: Sink(Ship(0)); Sink(Ship(2)); At(Event(3), null, Ship(1).Position); break;
                    case 9: Visit(2); Visit(4); Visit(6); Visit(11); break;
                    case 10:
                        foreach (int id in new[] { 7, 8, 9 }) Sink(game.State.Vessels.Single(v => v.Id == id));
                        Visit(1); break;
                    case 11: Sink(Ship(1)); Sink(Ship(2)); break;
                    case 12: Visit(8); Visit(9); Sink(Ship(1)); break;
                    case 13: Visit(0); Visit(12); Sink(Ship(4)); Sink(Ship(5)); Sink(Ship(6)); break;
                    case 14: Visit(0); Visit(1); Sink(Ship(0)); Visit(12); break;
                    case 15: for (int i = 1; i <= 5; i++) Sink(Ship(i)); break;
                }
                if (game.State.Failed || index != 0 && !game.State.ObjectiveComplete) throw new Exception("未达成主目标");
                game.Player.Position = new(0, 1200);
                Run(game, 0);
                string path = Path.Combine(root, "work", "eventprobe", $"mission-{index:00}.json");
                game.Save(path); game = new Simulation(content); game.Load(path);
                while (game.State.Notices.Count > 0 && !game.State.Completed)
                    game.Execute(new(CommandKind.ConfirmNotice, 1));
                if (!game.State.Completed || !game.State.Career.CompletedMissions.Contains(index)) throw new Exception("返航或结算未完成");
                Console.WriteLine($"PASS: {index:00} {content.Missions[index].File} 任务链、存读档和结算");
            }
            catch (Exception ex) { failures.Add($"{index:00} {content.Missions[index].File}: {ex.Message}"); }
        }
        // Exercise mission-specific failure rather than the generic cheat.
        foreach (int index in new[]{5,7,9,15})
        {
            try
            {
                var game = new Simulation(content);
                game.Start(index, false);
                game.State.NoticeMode = NoticeMode.Timed;
                int offset = 2 + content.Missions[0].Events.Length;
                if (index == 15)
                {
                    var exit = game.State.Events.Single(e => e.Id == offset);
                    var escaped = game.State.Vessels.Single(v => v.Id == exit.ShipOffset + exit.Definition.Parameters[0]);
                    escaped.Position = exit.Definition.Position;
                    Run(game, .05);
                }
                else
                {
                    int localDeathEvent = index == 5 ? 13 : index == 7 ? 0 : 1;
                    var ship = game.State.Vessels.First(v => v.RouteSource == index && v.EventId == offset + localDeathEvent);
                    if (index == 5)
                    {
                        var recovery = game.State.Events.Single(e => e.Id == offset);
                        game.Player.Position = recovery.Definition.Position;
                        Run(game, .05);
                    }
                    if (!ship.Active) throw new Exception("失败分支的目标未激活");
                    damage.Invoke(game, [ship, ship.Health + 1, index == 9]);
                }
                if (!game.State.Failed) throw new Exception("任务失败未触发");
                game.RestartCurrentMission();
                if (game.State.Failed || game.State.Completed || game.State.MissionIndex != index)
                    throw new Exception("失败后未能重新开始同一任务");
                Console.WriteLine($"PASS: {index - 1:00} 失败条件与同关重开");
            }
            catch (Exception ex) { failures.Add($"任务 {index - 1:00} 失败分支: {ex.Message}"); }
        }
        Console.WriteLine(string.Join(" / ",failures));}


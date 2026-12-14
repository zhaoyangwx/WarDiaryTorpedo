const fs=require('fs'),src=fs.readFileSync('pc-port/tests/Torpedo.Checks/CampaignChecks.cs','utf8');
let tests=src.slice(src.indexOf('var damage ='),src.indexOf('if (failures.Count > 0)')).replaceAll('game.UpdateMission(', 'Run(game, ').replace('Enumerable.Range(0, content.Missions.Count)','new[]{5,6,7,12}').replace('new[] { 5, 7, 9, 15 }','new[]{15}').replace('"pc-port", "outputs", "campaign-checks"','"work", "eventprobe"');
fs.writeFileSync('work/eventprobe/Program.cs',`using Torpedo.Core;
using System.Reflection;
string root=Environment.CurrentDirectory;
var content=new LegacyContent(Path.Combine(root,"pc-port/content/original"));
foreach(string mode in new[]{"direct","ships","lookup","both","step"}){
Console.WriteLine(mode);
void Run(Simulation g,double dt){
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var ships=(List<Vessel>)typeof(Simulation).GetField("activeAiShips",flags)!.GetValue(g)!;
var lookup=(Dictionary<int,Vessel>)typeof(Simulation).GetField("vesselById",flags)!.GetValue(g)!;
if(mode is "both" or "ships"){ships.Clear();ships.AddRange(g.State.Vessels.Where(v=>v.Id!=0&&v.Active&&v.Health>0));}
if(mode is "both" or "lookup"){lookup.Clear();foreach(var v in g.State.Vessels)lookup[v.Id]=v;}
if(mode=="step"&&dt>0)g.Step(dt);else g.UpdateMission(dt);
if(mode=="direct")Console.WriteLine($"{g.State.MissionIndex}: active={ships.Count} ids={lookup.Count} fired={string.Join(",",g.State.Events.Where(e=>e.TriggerCount>0).Select(e=>e.Id))}");
}
`+tests+'Console.WriteLine(string.Join(" / ",failures));}');

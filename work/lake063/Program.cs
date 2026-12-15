using Torpedo.Core;
using System.Reflection;
using System.Text.Json;
var sim=new Simulation(new LegacyContent("pc-port/content/original"));
sim.Load("work/lake063/before.json");
var move=typeof(Simulation).GetMethod("Move",BindingFlags.NonPublic|BindingFlags.Instance)!.CreateDelegate<Action<Vessel,double>>(sim);
var player=sim.Player;
sim.State.Depth=Depth.Surface;
sim.State.GodMode=false;
var pairs=JsonSerializer.Deserialize<int[][]>(File.ReadAllText("work/lake063/pairs.json"))!;
foreach(var group in pairs.GroupBy(p=>p[0])){
 int wins=0;
 foreach(var p in group){
 var start=new WorldPoint(p[1],p[2]);var end=new WorldPoint(p[3],p[4]);
 player.Position=start;player.Heading=Simulation.PreciseBearing(start,end);player.Speed=4;player.OrderedSpeed=4;
 int steps=(int)Math.Ceiling(start.Distance(end)/.2);
 for(int j=0;j<steps&&player.Speed>0;j++)move(player,start.Distance(end)/steps/(4*Simulation.LegacySpeedScale));
 if(player.Position.Distance(end)<.01&&player.Speed>0&&wins++==0)Console.WriteLine($"{group.Key} {start} -> {end}");
 }
 Console.WriteLine($"{group.Key}: {wins} / {group.Count()}");
}

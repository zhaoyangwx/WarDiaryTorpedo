using Torpedo.Core;
using System.Diagnostics;
var content=new LegacyContent("pc-port/content/original");
var s=new Simulation(content);
s.Load("pc-port/user-data/关卡/自由猎杀·全球海域.mission.json");
var m=s.Map;
var points=s.State.Vessels.Where(v=>v.Type==14).Select(v=>v.Position).ToList();
s.State.Vessels.RemoveRange(1,s.State.Vessels.Count-1);s.State.Events.Clear();s.State.RegionalHunt=null;
s.State.Paused=false;s.State.NavigationMode=NavigationMode.Target;s.State.Depth=Depth.Surface;
var tick=typeof(Simulation).GetMethod("UpdateNavigator",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.CreateDelegate<Action>(s);
var move=typeof(Simulation).GetMethod("Move",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.CreateDelegate<Action<Vessel,double>>(s);
var pl=s.Player;if(args.Length>0){pl.Type=int.Parse(args[0]);s.State.Submarine=SubmarineParameters.Original(pl.Type);}
var pairs=new[]{(new WorldPoint(32568,8220),new WorldPoint(32604,8040)),(new WorldPoint(32436,8292),new WorldPoint(32604,8040)),(new WorldPoint(33324,7872),new WorldPoint(33516,7728)),(new WorldPoint(33360,7860),new WorldPoint(33468,7764))};
foreach(var (start,end) in new[]{pairs[0],(pairs[0].Item2,pairs[0].Item1)})
foreach(var fps in new[]{60,75,100,144,200})
{
pl.Position=start;pl.Speed=0;pl.Heading=0;pl.Health=50;
bool ok=s.NavigateTo(end);
double min=1000;int i=0;double dt=1d/fps;
for(;i<50*fps&&s.State.NavigationTarget!=null;i++){
tick();
if(s.State.TargetHeading is double h){double d=Math.IEEERemainder(h-pl.Heading,360);double turn=s.State.Submarine.TurnRate*dt*1000/1024;pl.Heading=(pl.Heading+Math.Clamp(d,-turn,turn)+360)%360;}
double speed=s.State.Submarine.MaximumSpeed*s.State.Throttle/4d;
pl.Speed+=Math.Clamp(speed-pl.Speed,-dt*s.State.Submarine.Acceleration,dt*s.State.Submarine.Acceleration);pl.OrderedSpeed=speed;
if(pl.Speed>0)move(pl,dt);
if(m.Distance(pl.Position,new(32496,8172))<25)min=Math.Min(min,pl.Speed);
}
Console.WriteLine($"fps={fps} end={end.X} min={min:F2} residual={m.Distance(pl.Position,end):F1} time={i*dt:F2}");
}
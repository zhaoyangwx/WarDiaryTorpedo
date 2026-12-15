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
var random=new Random(104);foreach(var (start,end) in Enumerable.Range(0,55).Select(i=>(points[random.Next(points.Count)],points[random.Next(points.Count)]))){pl.Position=points.MinBy(p=>m.Distance(p,start));pl.Speed=0;pl.Heading=0;pl.Health=50;
var dest=points.MinBy(p=>m.Distance(p,end));
var watch=Stopwatch.StartNew();bool ok=s.NavigateTo(dest);double len=s.RemainingCourseDistance;
Console.WriteLine($"{pl.Position} -> {dest} {ok} {watch.ElapsedMilliseconds}ms {len:F0} wp={s.State.NavigationPath.Count}");
int i=0, dips=0;bool cruising=false;
for(;i<500000&&s.State.NavigationTarget!=null;i++){
tick();double dt=1d/60;
if(s.State.TargetHeading is double h){double d=Math.IEEERemainder(h-pl.Heading,360);double turn=s.State.Submarine.TurnRate*dt*1000/1024;pl.Heading=(pl.Heading+Math.Clamp(d,-turn,turn)+360)%360;}
double speed=s.State.Submarine.MaximumSpeed*s.State.Throttle/4d;
pl.Speed+=Math.Clamp(speed-pl.Speed,-dt*s.State.Submarine.Acceleration,dt*s.State.Submarine.Acceleration);pl.OrderedSpeed=speed;
move(pl,dt); if(pl.Speed>=.98*s.State.Submarine.MaximumSpeed)cruising=true; if(cruising&&pl.Speed<.9*s.State.Submarine.MaximumSpeed){if(m.Distance(pl.Position,dest)>50)dips++;cruising=false;}
}
Console.WriteLine($"residual={m.Distance(pl.Position,dest):F1} pos={pl.Position} dips={dips} steps={i} wp={s.State.NavigationPath.Count}");
}

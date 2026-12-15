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
foreach(var (a,b) in pairs.Take(2)){
var q=new Queue<(int,int)>();var seen=new HashSet<(int,int)>();q.Enqueue(((int)a.X,(int)a.Y));
while(q.TryDequeue(out var pt)&&seen.Count<200){if(!seen.Add(pt))continue;var(x,y)=pt;
foreach(var (u,v) in new[]{(12,0),(0,12),(-12,0),(0,-12)})if(m.DepthAt(x+u,y+v)<3)q.Enqueue((x+u,y+v));}
foreach(var (x,y) in seen)foreach(var (u,v) in new[]{(24,0),(0,24),(-24,0),(0,-24),(12,12),(-12,12),(12,-12),(-12,-12)})if(!seen.Contains((x+u,y+v))&&m.DepthAt(x+u,y+v)<3)Console.WriteLine($"{x},{y} => {x+u},{y+v}");}
foreach(var (start,end) in pairs.Concat(pairs.Select(p=>(p.Item2,p.Item1)))){pl.Position=start;pl.Speed=0;pl.Heading=0;pl.Health=50;var dest=end;
var watch=Stopwatch.StartNew();bool ok=s.NavigateTo(dest);double len=s.RemainingCourseDistance;
Console.WriteLine($"{pl.Position} -> {dest} {ok} {watch.ElapsedMilliseconds}ms {len:F0} wp={s.State.NavigationPath.Count}");
Console.WriteLine(string.Join(" ",s.State.NavigationPath));int i=0, dips=0;bool cruising=false;
for(;i<3000&&s.State.NavigationTarget!=null;i++){
tick();double dt=1d/60;
if(s.State.TargetHeading is double h){double d=Math.IEEERemainder(h-pl.Heading,360);double turn=s.State.Submarine.TurnRate*dt*1000/1024;pl.Heading=(pl.Heading+Math.Clamp(d,-turn,turn)+360)%360;}
double speed=s.State.Submarine.MaximumSpeed*s.State.Throttle/4d;
pl.Speed+=Math.Clamp(speed-pl.Speed,-dt*s.State.Submarine.Acceleration,dt*s.State.Submarine.Acceleration);pl.OrderedSpeed=speed;
if(pl.Speed>0)move(pl,dt); if(start.X==32568 || dest.X==32568) if(i%30==0||s.State.NavigationTarget==null)Console.WriteLine($"{i} {pl.Position.X:F1} {pl.Position.Y:F1} {pl.Heading:F1} {pl.Speed:F1} {s.State.NavigationPath.Count}"); if(pl.Speed>=.98*s.State.Submarine.MaximumSpeed)cruising=true; if(cruising&&pl.Speed<.9*s.State.Submarine.MaximumSpeed){if(m.Distance(pl.Position,dest)>50)dips++;cruising=false;}
}
Console.WriteLine($"residual={m.Distance(pl.Position,dest):F1} pos={pl.Position} dips={dips} steps={i} wp={s.State.NavigationPath.Count}");
}

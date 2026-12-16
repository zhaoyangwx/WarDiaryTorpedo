using Torpedo.Core;
using System.Diagnostics;
var content = new LegacyContent("pc-port/content/original");
var game = new Simulation(content);
game.Load("pc-port/user-data/关卡/自由猎杀·全球海域.mission.json");
game.State.Paused=false;
game.State.NoticeMode=NoticeMode.Timed;
var view=new RecordedView(game.Player.Position,1,28);
var recorder=new BattleRecorder(game,"work/replay-check","pc-port/content/audio",new("test","test","test",content.Language,DateTime.Now),view);
double total=0,max=0;
for(int i=0;i<240;i++){
game.Step(1d/60);
var t=Stopwatch.StartNew();recorder.Capture(game.LastStepSeconds,view);
total+=t.Elapsed.TotalMilliseconds;max=Math.Max(max,t.Elapsed.TotalMilliseconds);
}
recorder.Dispose();
Console.WriteLine($"ships {game.State.Vessels.Count} events {game.State.Events.Count} capture avg {total/240} peak {max} size {new FileInfo(recorder.PathName).Length}");
using(var file=new BattleReplay(recorder.PathName)){
var timer=Stopwatch.StartNew();for(int i=0;i<240;i++)file.Seek((i+1)/60d);
Console.WriteLine($"seek {timer.ElapsedMilliseconds}ms {file.Game.Player.Position} {file.Duration}");}
File.Delete(recorder.PathName);

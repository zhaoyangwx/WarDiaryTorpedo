#:project ../../pc-port/src/Torpedo.Core/Torpedo.Core.csproj
#:property PublishAot=false
using System.Diagnostics;
using Torpedo.Core;
var game = new Simulation(new LegacyContent("pc-port/content/original"));
game.Load("pc-port/user-data/关卡/自由猎杀·全球海域.mission.json");
if (game.Map.Width != 57600 || game.Map.Height != 28800 || game.Map.DepthAt(game.Player.Position.X, game.Player.Position.Y) >= 3)
    throw new Exception("Invalid global map or starting point.");
var watch = Stopwatch.StartNew();
for (int i=0;i<600;i++) game.Step(1d/60);
if (game.State.Seconds < 9.9 || game.State.Failed) throw new Exception("Global simulation did not progress");
Console.WriteLine($"Initial simulation: {game.State.Seconds:F1} game seconds in {watch.Elapsed.TotalSeconds:F2}s");
string save = "work/global-chart/roundtrip.json";
game.Save(save);
game.Load(save);
Console.WriteLine($"Roundtrip: {game.State.Vessels.Count} vessels, {game.State.Events.Count} events");

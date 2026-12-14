using Torpedo.Core;
string dir="pc-port/user-data/海图";
Directory.CreateDirectory(dir);
foreach(var path in Directory.GetFiles("pc-port/content/regions","*.dat")){
 var chart=RegionalChart.Load(path);
 var output=Path.Combine(dir,Path.GetFileNameWithoutExtension(path)+".chart");
 if(!File.Exists(output))chart.Save(output);
 foreach(string file in new[]{output,Path.ChangeExtension(path,".places.json")}){
  var actual=RegionalChart.Load(file);
  if(!actual.Terrain.SequenceEqual(chart.Terrain)||!actual.Places.SequenceEqual(chart.Places))throw new Exception(file);
 }
 Console.WriteLine($"{output} {chart.Places.Length} OK");
}

using System.Reflection;
using System.Text.Json;
using Torpedo.Core;
const string folder="work/port-audit/";
var content=new LegacyContent(Path.GetFullPath("pc-port/content/original"));
var type=Assembly.Load("Torpedo.Desktop").GetType("Torpedo.Desktop.OriginalArt")!;
using var art=(IDisposable)Activator.CreateInstance(type,content)!;
var render=type.GetMethod("RenderMapTile",BindingFlags.NonPublic|BindingFlags.Instance)!;
var configure=type.GetMethod("Configure")!;
var data=JsonDocument.Parse(File.ReadAllText(folder+"fix.json")).RootElement;
var scores=new List<int[]>();
foreach(bool global in new[]{true}){
 string stem="pc-port/content/regions/world",source=folder+"base";
 LegacyMap Load(string name)=>new(File.ReadAllBytes(name+".dat"),true);
 Dictionary<(int,int),RegionalPlace> Places(string name)=>JsonSerializer.Deserialize<RegionalPlace[]>(File.ReadAllText(name+".places.json"))!.Where(p=>p.TileSprite!=0).ToDictionary(p=>((int)p.Position.X/24,(int)p.Position.Y/24));
 var old=Load(source);var map=Load(stem);var before=Places(source);var after=Places(stem);
 var entries=data.GetProperty(global?"results":"records").EnumerateArray().ToArray();
 int Val(JsonElement e,string key)=>e.GetProperty(key).GetInt32();
{
 int index=0;
 foreach(var e in entries){
 int ox=Val(e,global?"ox":"oldX"),oy=Val(e,global?"oy":"oldY");
 if(!new[]{58,196,390,427,434,440,571}.Any(id=>Math.Abs(ox-Val(entries[id],"ox"))<=10&&Math.Abs(oy-Val(entries[id],"oy"))<=10)){index++;continue;} int left=Math.Clamp(ox-4,0,map.Columns-10),top=Math.Clamp(oy-4,0,map.Rows-10);
 using var image=new Bitmap(432,162);
 using var g=Graphics.FromImage(image);configure.Invoke(null,[g]);g.Clear(Color.FromArgb(38,83,107));
 var metrics=new int[5];
 for(int side=0;side<2;side++){
 var dec=side==0?before:after;
 for(int i=0;i<9;i++)for(int j=0;j<9;j++)
 render.Invoke(art,[g,side==0?old:map,dec,left+i,top+j,side*216+24*i,j*18,null,true]);
 g.Flush();
 if(side==1&&e.GetProperty("tiles").GetArrayLength()>0){
 int xx=216+(Val(e,"x")-left)*24,yy=(Val(e,"y")-top)*18;
 string dir=e.GetProperty("dir").GetString()!;
 bool horiz=dir=="N"||dir=="S";
 int len=horiz?48:36;
 for(int u=0;u<len;u++)for(int v=-5;v<(horiz?6:24);v++){
 int X=xx+(horiz?u:dir=="E"?47-v:v),Y=yy+(!horiz?u:dir=="S"?17-v:v);
 if(X<216||X>=432||Y<0||Y>=162)continue;
 var c=image.GetPixel(X,Y);
 if(Green(c))metrics[v>=0?2:3]++;
 if(v==-3&&Blue(c))metrics[4]++;
 }
 }
 bool Green(Color c)=>c.G>c.B*1.3&&c.G>c.R*1.3;
 bool Blue(Color c)=>c.B>c.R*1.4&&c.B>c.G*1.05;
 int Jump(int x,int y,int dx,int dy){
 var c=image.GetPixel(side*216+x,y);var d=image.GetPixel(side*216+x+dx,y+dy);
 return Green(c)&&Blue(d)||Blue(c)&&Green(d)?1:0;
 }
 for(int i=0;i<9;i++)for(int j=0;j<9;j++){
 bool Dock(int a,int b)=>dec.TryGetValue((left+a,top+b),out var p)&&p.TileSprite>=386;
 if(i>0&&(Dock(i,j)||Dock(i-1,j)))for(int k=0;k<18;k++)metrics[side]+=Jump(i*24-1,j*18+k,1,0);
 if(j>0&&(Dock(i,j)||Dock(i,j-1)))for(int k=0;k<24;k++)metrics[side]+=Jump(i*24,j*18-1,0,1);
 }
 }
 scores.Add(metrics);
 image.Save(folder+(global?"f":"r")+index+++".png");
 }
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var dt=type.Assembly.GetType("Torpedo.Desktop.Direct2DSeaCanvas")!;
using var canvas=(IDisposable)Activator.CreateInstance(dt,[new Simulation(content),art])!;
var overlay=(System.Collections.Concurrent.ConcurrentDictionary<(int,int,bool,bool),int[]>)dt.GetField("overlayPixels",flags)!.GetValue(canvas)!;
foreach(var p in after.Values.Where(p=>p.OverlayOnly||p.MirrorX)){
 var key=(p.TileSprite,p.QuarterTurns,p.MirrorX,p.OverlayOnly);
 if(!overlay.ContainsKey(key))overlay[key]=(int[])dt.GetMethod("CreateOverlayPixels",flags)!.Invoke(canvas,[p])!;
}
int diff=0,count=0;
using var im=new Bitmap(24,18);using var gg=Graphics.FromImage(im);configure.Invoke(null,[gg]);
foreach(var group in after.Where(pair=>pair.Value.TileSprite>=386).GroupBy(pair=>(pair.Key.Item1/32,pair.Key.Item2/32))){
 var (cx,cy)=group.Key;int rows=Math.Min(32,1200-cy*32);
 var pix=(int[])dt.GetMethod("BuildChunkPixels",flags)!.Invoke(canvas,[map,after,cx,cy,32,rows])!;
 foreach(var pair in group){
 var (x,y)=pair.Key;
 gg.Clear(Color.FromArgb(38,83,107));render.Invoke(art,[gg,map,after,x,y,0,0,null,true]);gg.Flush();
 int n=0;
 for(int j=0;j<18;j++)for(int i=0;i<24;i++)if(im.GetPixel(i,j).ToArgb()!=pix[(y%32*18+j)*768+x%32*24+i])n++;
 count++;if(n!=0&&++diff<6)Console.WriteLine($"{pair.Value.Name} {n}");
 }
}
Console.WriteLine($"Compared {count} tiles, differing: {diff}");
}

var game=new Simulation(content);
game.StartCustomMission("pc-port/user-data/关卡/自由猎杀·全球海域.mission.json");
var places=game.State.RegionalPlaces;
if(!places.SequenceEqual(JsonSerializer.Deserialize<RegionalPlace[]>(File.ReadAllText("pc-port/content/regions/world.places.json"))) || !game.State.CustomMap.SequenceEqual(File.ReadAllBytes("pc-port/content/regions/world.dat")))throw new Exception("content mismatch");
Console.WriteLine($"loaded {game.State.CustomMissionName} {places.Count(p=>p.Port)} ports");



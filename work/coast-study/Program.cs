using System.Reflection;
using Torpedo.Core;
var content=new LegacyContent(Path.GetFullPath("pc-port/content/original"));
var type=Assembly.Load("Torpedo.Desktop").GetType("Torpedo.Desktop.OriginalArt")!;
using var art=(IDisposable)Activator.CreateInstance(type,content)!;
var draw=type.GetMethod("DrawMap")!;
var configure=type.GetMethod("Configure")!;
var ensure=type.GetMethod("EnsureMap")!;
int Mask(byte[] bytes,int x,int y,int rows,int header){
 int m=0;
 for(int j=0;j<3;j++) for(int i=0;i<3;i++){
 int data=bytes[header+(x+i/2)*rows+y+j/2];
 if(((data>>(6-2*(i%2)-4*(j%2)))&3)==3)m|=1<<(3*j+i);
 }
 return m;
}
string Pattern(int m)=>string.Join("/",Enumerable.Range(0,3).Select(j=>string.Concat(Enumerable.Range(0,3).Select(i=>(m&(1<<(j*3+i)))!=0?"L":"."))));
var bytes=LegacyMap.CreateBlank(97,49);
for(int m=0;m<512;m++)for(int j=0;j<3;j++)for(int i=0;i<3;i++)
 if((m&(1<<(j*3+i)))!=0)bytes[3+(m%32*3+1+i/2)*49+m/32*3+1+j/2]|=(byte)(3<<(6-2*(i%2)-4*(j%2)));
var synthetic=new LegacyMap(bytes,true);
ensure.Invoke(art,[synthetic,Array.Empty<RegionalPlace>()]);
var bitmap=(Bitmap)type.GetProperty("Map")!.GetValue(art)!;
using var baseline=new Bitmap("work/coast-study/baseline.png");
using var pairs=new Bitmap(1060,816);
using var canvas=Graphics.FromImage(pairs);
configure.Invoke(null,[canvas]);canvas.Clear(Color.FromArgb(22,40,50));
int index=0;
for(int m=0;m<512;m++){
 int x=(m%32*3+1)*24,y=(m/32*3+1)*18;
 if((m&341) is not (273 or 84)){
 for(int j=0;j<18;j++)for(int i=0;i<24;i++)if(baseline.GetPixel(x+i,y+j)!=bitmap.GetPixel(x+i,y+j))throw new Exception(Pattern(m));
 continue;
 }
 int dx=index%4*265+6,dy=index/4*102+2;
 canvas.DrawString($"{Pattern(m)}   Before / After",SystemFonts.DefaultFont,Brushes.White,dx,dy);
 canvas.DrawImage(baseline,new Rectangle(dx,dy+22,96,72),x,y,24,18,GraphicsUnit.Pixel);
 canvas.DrawImage(bitmap,new Rectangle(dx+106,dy+22,96,72),x,y,24,18,GraphicsUnit.Pixel);
 index++;
}
pairs.Save("work/coast-study/pairs.png");var d2d=type.Assembly.GetType("Torpedo.Desktop.Direct2DSeaCanvas")!;
using var control=(IDisposable)Activator.CreateInstance(d2d,new Simulation(content),art)!;
var build=d2d.GetMethod("BuildChunkPixels",BindingFlags.NonPublic|BindingFlags.Instance)!;
var px=(int[])build.Invoke(control,[synthetic,new Dictionary<(int,int),RegionalPlace>(),0,0,96,48])!;
foreach(double scale in Camera.ZoomLevels){
 using var preview=new Bitmap(192,144);using var target=Graphics.FromImage(preview);configure.Invoke(null,[target]);
 for(int m=0;m<512;m++){
 int x=(m%32*3+1)*24,y=(m/32*3+1)*18;
 if((m&341) is not (273 or 84))continue;
 draw.Invoke(art,[target,new WorldPoint(-x*scale,-y*scale),scale,preview.Size]);
 using var expected=new Bitmap(192,144);using var refG=Graphics.FromImage(expected);configure.Invoke(null,[refG]);
refG.DrawImage(bitmap,new Rectangle(0,0,(int)(24*scale),(int)(18*scale)),x,y,24,18,GraphicsUnit.Pixel);
for(int j=0;j<18*scale;j++)for(int i=0;i<24*scale;i++){
 int sx=x+(int)((i+.5)/scale),sy=y+(int)((j+.5)/scale);
 if(px[sy*bitmap.Width+sx]!=bitmap.GetPixel(sx,sy).ToArgb())throw new Exception($"D2D mismatch {m} {sx},{sy}");
 int actual=preview.GetPixel(i,j).ToArgb();
if(scale==.5){
 if(Enumerable.Range(0,4).Any(k=>bitmap.GetPixel(sx-k%2,sy-k/2).ToArgb()==actual))continue;
}
if(actual!=expected.GetPixel(i,j).ToArgb())throw new Exception($"scale {scale} mismatch {i},{j}");
 }
 }
 Console.WriteLine($"PASS {scale}x");
}int[,] edges=new int[512,4];
for(int m=0;m<512;m++){
 int x=(m%32*3+1)*24,y=(m/32*3+1)*18;
 for(int side=0;side<4;side++) for(int k=0;k<(side<2?18:24);k++){
 var c=bitmap.GetPixel(x+(side<2?side*23:k),y+(side<2?k:(side-2)*17));
 if(c.G>c.B && c.G>c.R) edges[m,side]|=1<<k;
 }
}
int Gap(int m,int n,int side)=>System.Numerics.BitOperations.PopCount((uint)(edges[m,side]^edges[n,side-1]));
var examples=new List<(int x,int y,int m,int n,int side,int gap)>();
foreach(var stem in new[]{"original/be","regions/bay-andaman-southeast","regions/world"}){
 var data=File.ReadAllBytes("pc-port/content/"+stem+".dat");
 var map=new LegacyMap(data,data[0]==0);
 int w=map.Columns-1,h=map.Rows-1;
 var masks=new int[w,h];int[] counts=new int[512];int[] gaps=new int[25];
 var docks=new HashSet<(int,int)>();
 if(stem.StartsWith("regions"))foreach(var p in System.Text.Json.JsonSerializer.Deserialize<RegionalPlace[]>(File.ReadAllText("pc-port/content/"+stem+".places.json"))!)if(p.TileSprite>=386)docks.Add(((int)p.Position.X/24,(int)p.Position.Y/24));
 for(int x=0;x<w;x++)for(int y=0;y<h;y++) counts[masks[x,y]=Mask(data,x,y,h+1,data[0]==0?5:3)]++;
 using var file=new StreamWriter("work/coast-study/new-"+Path.GetFileName(stem)+".csv");
 file.WriteLine("column,row,edge,landPixelsMismatch,pattern,neighbor,worldX,worldY");
 var suspects=new HashSet<(int,int)>();
int prior=0,after=0,other=0;
var patterns=new Dictionary<string,int>();
 for(int x=0;x<w;x++)for(int y=0;y<h;y++)for(int s=1;s<=3;s+=2){
 int nx=x+(s==1?1:0),ny=y+(s==3?1:0);
 if(nx>=w||ny>=h||docks.Contains((x,y))||docks.Contains((nx,ny)))continue;
 int m=masks[x,y],n=masks[nx,ny],gap=Gap(m,n,s);gaps[gap]++;
 bool badM=(m&341) is 273 or 84,badN=(n&341) is 273 or 84;
int revised=Gap(badM?m&~16:m,badN?n&~16:n,s);
if(revised>=5) after++;
if(gap<5)continue;
prior++;
if(!badM&&!badN){
 other++;
 string key=Pattern(m)+" "+Pattern(n);
 patterns[key]=patterns.GetValueOrDefault(key)+1;
}
 file.WriteLine($"{x},{y},{(s==1?"E":"S")},{gap},{Pattern(m)},{Pattern(n)},{nx*24},{ny*24}");
 foreach(var p in new[]{(x,y),(nx,ny)})if((masks[p.Item1,p.Item2]&341) is 273 or 84)suspects.Add(p);
 if(stem=="regions/world")examples.Add((x,y,m,n,s,gap));
 }
 Console.WriteLine($"before {prior} after {after} other {other} "+string.Join(",",patterns.OrderByDescending(p=>p.Value).Take(5))); Console.WriteLine($"{stem}: diagonal-land {counts.Where((c,m)=>(m&341) is 273 or 84).Sum()}, affected {suspects.Count}, gaps "+string.Join(",",gaps.Select((n,i)=>$"{i}={n}").Where(s=>!s.EndsWith("=0"))));
}
Console.WriteLine(string.Join("\n",examples.GroupBy(p=> (p.m&341) is 273 or 84?p.m:p.n).OrderByDescending(g=>g.Count()).Take(16).Select(g=>$"{Pattern(g.Key)} {g.Count()}")));
var world=new LegacyMap(File.ReadAllBytes("pc-port/content/regions/world.dat"),true);
ensure.Invoke(art,[world,Array.Empty<RegionalPlace>()]);
using var sheet=new Bitmap(960,540);
using var g=Graphics.FromImage(sheet);
foreach(var (x,y,i) in new[]{(61,1154,0),(205,1115,1),(383,347,2),(645,157,3),(718,959,4),(731,951,5)}){
 using var preview=new Bitmap(320,270);using var target=Graphics.FromImage(preview);configure.Invoke(null,[target]);
 draw.Invoke(art,[target,new WorldPoint(160-(x+.5)*96,135-(y+1)*72),4d,preview.Size]);
 g.DrawImageUnscaled(preview,i%3*320,i/3*270);
}
sheet.Save("work/coast-study/fixed.png");




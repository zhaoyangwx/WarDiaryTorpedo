using Torpedo.Core;
using System.Reflection;
ApplicationConfiguration.Initialize();
var type=Assembly.Load("Torpedo.Desktop").GetType("Torpedo.Desktop.TerrainEditor")!;
using var form=(Form)Activator.CreateInstance(type,[new LegacyContent(Path.GetFullPath("pc-port/content/original")),Environment.CurrentDirectory])!;
form.ShowInTaskbar=false;form.Opacity=0;form.Show();Application.DoEvents();
foreach(int width in new[]{form.Width,960,720}){
form.Width=width;Application.DoEvents();
Console.WriteLine($"{form.ClientSize} {form.Padding}");
foreach(Control c in form.Controls){Console.WriteLine($"{c.GetType().Name} {c.Bounds}");if(c.Dock==DockStyle.Right)foreach(Control k in c.Controls)Console.WriteLine(k.Bounds);}
}

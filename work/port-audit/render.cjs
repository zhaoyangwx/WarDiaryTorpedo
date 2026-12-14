const fs=require('fs'),d=__dirname+'/';
let s=fs.readFileSync(d+'Program.txt','utf8').replaceAll('\r','').replace('data.json','fix.json').replace('false,true','true').replace(/ string stem=.*\n string source=.*/, ' string stem=folder+"fix",source=folder+"base";').replace(/ if\(global\)\{[\s\S]*? int index=0;/,' int index=0;').replace('new int[2]','new int[5]').replace(' g.Flush();',` g.Flush();
 if(side==1&&e.GetProperty("tiles").GetArrayLength()>0){
 int xx=216+(Val(e,"x")-left)*24,yy=(Val(e,"y")-top)*18;
 string dir=e.GetProperty("dir").GetString()!;
 bool horiz=dir=="N"||dir=="S";
 int len=horiz?48:36;
 for(int u=0;u<len;u++)for(int v=-5;v<5;v++){
 int X=xx+(horiz?u:dir=="E"?47-v:v),Y=yy+(!horiz?u:dir=="S"?17-v:v);
 if(X<216||X>=432||Y<0||Y>=162)continue;
 var c=image.GetPixel(X,Y);
 if(Green(c))metrics[v>=0?2:3]++;
 if(v==-3&&Blue(c))metrics[4]++;
 }
 }`).replace('scores.json','finalscores.json').replace('global?"w"','global?"f"');
fs.writeFileSync(d+'Program.cs',s);

let fs=require('fs'),p='pc-port/关卡编辑器说明.md',x=fs.readFileSync(p,'utf8');
let s=x.replaceAll('\r','').replace('选择区域底图的 .dat 文件。若同目录有同名 .places.json，会一并加载港口和城市标记。默认打开随程序附带的海图目录。','选择单文件海图 `.chart` 或旧版 `.dat`。默认打开自定义海图目录，目录不存在时使用程序附带的区域地图目录。').replace(/## 地图编辑器与海图地点编辑器[\s\S]*?## 全球海域/,`## 地图编辑器

从“PC扩展 → 地图编辑器”打开或新建海图。地形、港口、城市和建筑图块共用一个画布。切换工具时保持当前视野。中键拖动平移，滚轮缩放，网格默认开启。

- **地形**　选深水、中水、浅水或陆地图标，左键绘制，右键取样。空心框显示笔刷宽度。绘制不会删除建筑。
- **地点**　按 Esc 或点斜线图标退出绘制，再点选港口或城市。使用“添加港口”或“添加城市”后在地图落点。修改名称或位置时，同名建筑随地点更新。
- **码头**　先选择所属港口，再点仰光港或墨吉港素材，左键放置或替换图块。选择移动笔刷可拖动图块，删除笔刷只删除点击的图块。
- **历史与保存**　Ctrl+Z 撤销，Ctrl+Y 或 Ctrl+Shift+Z 重做。所有笔刷按操作顺序共用历史。Ctrl+S 打开另存窗口，一份 \`.chart\` 包含地形和全部地点数据，默认目录为 \`pc-port/user-data/海图/\`。

旧地图可选同名的 \`.dat\` 或 \`.places.json\` 打开。只有地形文件时直接加载空地点列表。若只有地点文件，先打开底图，再选择地点文件，确认后替换当前地点和图块。另存不会改动旧文件。

## 全球海域`).replace(/独立地形为 .*?编辑关卡时打开关卡文件。/,'编辑海图请打开 `pc-port/user-data/海图/world.chart`。旧版双文件保留在 `pc-port/content/regions/`，两种格式的文件各自独立。').replace('打开 world.dat','打开 world.chart');
fs.writeFileSync(p,s.replaceAll('\n',x.includes('\r\n')?'\r\n':'\n'));
p='pc-port/src/Torpedo.Desktop/MissionEditor.cs';x=fs.readFileSync(p,'utf8');fs.writeFileSync(p,x.replace('        using var file = new OpenFileDialog { Title = "选择区域海图"', '        var charts = Path.Combine(root, "pc-port", "user-data", "海图");'+(x.includes('\r\n')?'\r\n':'\n')+'        using var file = new OpenFileDialog { Title = "选择区域海图"').replace('InitialDirectory = Path.Combine(AppContext.BaseDirectory, "regions")','InitialDirectory = Directory.Exists(charts) ? charts : Path.Combine(AppContext.BaseDirectory, "regions")'))

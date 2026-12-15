$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stage="$pwd/work/nav063"
$rel='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json'
$archive="$pwd/release/WarDiaryTorpedo-v0.6.3.zip"
$enc=[Text.Encoding]::GetEncoding(936)
function Get-NavArchiveHashes([string]$path) {
 $zip=[IO.Compression.ZipFile]::Open($path,[IO.Compression.ZipArchiveMode]::Read,$enc)
 $map=@{}
 try {foreach($entry in $zip.Entries){$stream=$entry.Open(); try{$map.Add($entry.FullName,(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash)}finally{$stream.Dispose()}}}finally{$zip.Dispose()}
 return $map
}
$changes=@{}
$changes[$rel]="$pwd/$rel"
foreach($file in 'Torpedo.Core.dll','Torpedo.Core.pdb','Torpedo.Desktop.dll','Torpedo.Desktop.pdb','Torpedo.Desktop.exe'){$changes[$file]="$stage/publish/$file"}
if((Get-FileHash "$pwd/release/v0.6.3/$rel").Hash -ne (Get-FileHash "$stage/before.json").Hash){throw 'release changed'}
$hashes=Get-NavArchiveHashes $archive
foreach($name in $changes.Keys){if($hashes["v0.6.3/$name"] -ne (Get-FileHash "$pwd/release/v0.6.3/$name").Hash){throw "archive differs $name"}}
Copy-Item -LiteralPath $archive -Destination "$stage/before.zip"
Copy-Item -LiteralPath $archive -Destination "$stage/updated.zip"
$zip=[IO.Compression.ZipFile]::Open("$stage/updated.zip",[IO.Compression.ZipArchiveMode]::Update,$enc)
try{foreach($name in $changes.Keys){
$key="v0.6.3/$name"
$stream=$zip.GetEntry($key).Open()
try{$stream.SetLength(0);$bytes=[IO.File]::ReadAllBytes($changes[$name]);$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
$hashes[$key]=(Get-FileHash $changes[$name]).Hash
}}finally{$zip.Dispose()}
$after=Get-NavArchiveHashes "$stage/updated.zip"
if($after.Count -ne $hashes.Count){throw 'entry count'}
foreach($name in $hashes.Keys){if($after[$name] -ne $hashes[$name]){throw "zip mismatch $name"}}
foreach($name in $changes.Keys){$target="$pwd/release/v0.6.3/$name"; Copy-Item -LiteralPath $changes[$name] -Destination $target -Force; if((Get-FileHash $target).Hash -ne $after["v0.6.3/$name"]){throw "copy error $name"}}
Copy-Item -LiteralPath "$stage/updated.zip" -Destination $archive -Force
if((Get-FileHash $archive).Hash -ne (Get-FileHash "$stage/updated.zip").Hash){throw 'zip copy'}
"Verified $($after.Count) ZIP entries and $($changes.Count) replacements"

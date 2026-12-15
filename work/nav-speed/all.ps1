. pc-port/scripts/common.ps1
Invoke-Dotnet build work/nav-speed/Probe.csproj -c Release --no-restore | Select-Object -Last 4
foreach($boat in 0,1,2){ Invoke-Dotnet work/nav-speed/bin/Release/net10.0/Probe.dll $boat > "work/nav-speed/boat$boat.log" }
Copy-Item work/nav-speed/boat0.log work/nav-speed/after.log -Force
node work/nav-speed/stat.cjs

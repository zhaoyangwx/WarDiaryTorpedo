. pc-port/scripts/common.ps1
Invoke-Dotnet run --project work/nav-speed/Probe.csproj -c Release > work/nav-speed/after.log
node work/nav-speed/stat.cjs

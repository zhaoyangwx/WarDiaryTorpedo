. pc-port/scripts/common.ps1
Invoke-Dotnet build work/nav-speed/Probe.csproj -c Release --no-restore | Select-Object -Last 4
foreach($n in 0,1,2){Invoke-Dotnet work/nav-speed/bin/Release/net10.0/Probe.dll $n > work/nav-bay/global$n; Get-Content work/nav-bay/global$n | Select-String 'residual=' | Where-Object {$_ -notmatch 'residual=0.0'} | Select-Object -First 6}

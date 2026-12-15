. pc-port/scripts/common.ps1
Invoke-Dotnet build work/nav-curve/probe/Probe.csproj -c Release | Select-Object -Last 4
foreach($n in 0,1,2){Invoke-Dotnet work/nav-curve/probe/bin/Release/net10.0/Probe.dll $n > work/nav-curve/global$n; Get-Content work/nav-curve/global$n | Select-String 'residual=' | Where-Object {$_ -notmatch 'residual=0.0'} | Select-Object -First 6}


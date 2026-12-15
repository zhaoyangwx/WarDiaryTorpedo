. pc-port/scripts/common.ps1
Invoke-Dotnet build work/nav-roll/Probe.csproj -c Release --no-restore | Select-Object -Last 5
foreach($n in 0,1,2){Invoke-Dotnet work/nav-roll/bin/Release/net10.0/Probe.dll $n > work/nav-roll/boat$n; Get-Content work/nav-roll/boat$n | Select-String 'residual' | Where-Object {$_ -notmatch '302.9|residual=0.0'}}


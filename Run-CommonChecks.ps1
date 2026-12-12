$ErrorActionPreference='Stop'
$w=$PSScriptRoot
if((git -C $w branch --show-current) -ne 'debug/common-mechanics'){throw 'Unexpected branch'}
Push-Location $w
try{
function Invoke-Probe($method,$name,$quit){
if((Get-Process Unity -ErrorAction SilentlyContinue)){throw 'occupied'}
if(Test-Path Temp/UnityLockfile){$l=[IO.File]::Open("$w/Temp/UnityLockfile","Open","Read","None");$l.Close()}
$p=Start-Process 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3c1/Editor/Unity.exe' -WindowStyle Hidden -ArgumentList "-batchmode -nographics -projectPath `"$w`" -logFile `"$w/../$name.log`" -executeMethod $method $quit" -PassThru
if(!$p.WaitForExit(150000)){$p.Kill();$p.WaitForExit();throw 'timeout'}
Write-Host "$name exit=$($p.ExitCode)"
if($p.ExitCode -ne 0){throw "Failed: $name"}
}
$failures=@(); $stamp=Get-Date -Format yyyyMMdd-HHmmss
try { Invoke-Probe ValidateFanhuaMechanismLab.Run "lab-$stamp" '' } catch { $failures += $_.Exception.Message; Write-Warning $_ }
try { Invoke-Probe GrayRuleChecks.Run "gray-$stamp" '-quit' } catch { $failures += $_.Exception.Message; Write-Warning $_ }
try { Invoke-Probe ValidateLearningFiveCollision.Run "wall-$stamp" '' } catch { $failures += $_.Exception.Message; Write-Warning $_ }
try { Invoke-Probe CommonMechanicsProbe.Run "common-$stamp" '' } catch { $failures += $_.Exception.Message; Write-Warning $_ }
if($failures.Count){throw ($failures -join ", ")}
}finally{Pop-Location}

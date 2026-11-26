# Compila FX-991 Sim con el compilador de C# que ya trae Windows (.NET Framework 4.x).
# Uso:  .\build.ps1          -> Calc991.exe
#       .\build.ps1 -Test    -> calctest.exe (consola: corre las pruebas y guarda capturas en %TEMP%)
param([switch]$Test)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$src = "Calc991.cs", "MathDisplay.cs", "Keys.cs"
if ($Test) {
    & $csc /nologo /codepage:65001 /define:TEST /target:exe /out:calctest.exe /r:System.Numerics.dll $src
} else {
    & $csc /nologo /codepage:65001 /optimize+ /target:winexe /out:Calc991.exe /r:System.Numerics.dll $src
}

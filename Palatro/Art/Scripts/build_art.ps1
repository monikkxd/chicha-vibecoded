# Regenera el arte de Palatro con Aseprite.
#   PNG (los que usa Unity) -> Assets/Resources/Art
#   .aseprite (para retocar)  -> Art/Source
# Uso: powershell -ExecutionPolicy Bypass -File Art/Scripts/build_art.ps1
# Ojo: si retocas un .aseprite a mano y vuelves a ejecutar este script, se sobrescribe.

$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$ase = Join-Path ${env:ProgramFiles(x86)} "Steam\steamapps\common\Aseprite\Aseprite.exe"
if (-not (Test-Path $ase)) { $ase = (Get-Command aseprite -ErrorAction Stop).Source }

$out = Join-Path $root "Assets\Resources\Art"
$src = Join-Path $root "Art\Source"
New-Item -ItemType Directory -Force $out, $src | Out-Null

# Lua no admite el BOM de UTF-8: se quita antes de ejecutar.
$script = Join-Path $PSScriptRoot "build_art.lua"
$bytes = [System.IO.File]::ReadAllBytes($script)
if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
    [System.IO.File]::WriteAllBytes($script, $bytes[3..($bytes.Length - 1)])
}

# Aseprite es una app de ventana: hay que esperar al proceso para saber si fue bien.
$err = Join-Path $env:TEMP "palatro_aseprite_err.txt"
$p = Start-Process $ase -ArgumentList "-b", "--script-param", "out=$out", "--script-param", "src=$src", "--script", "`"$script`"" `
    -Wait -PassThru -NoNewWindow -RedirectStandardError $err
$errors = Get-Content $err -ErrorAction SilentlyContinue
if ($p.ExitCode -ne 0 -or $errors) { $errors; throw "Aseprite fallo (codigo $($p.ExitCode))" }
Write-Host "Arte generado en $out"

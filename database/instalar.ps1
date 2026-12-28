<#
.SYNOPSIS
    Crea la base OsmiozEntradas con sus tablas, procedimientos y datos de prueba.
.EXAMPLE
    ./database/instalar.ps1
    ./database/instalar.ps1 -Servidor ".\SQLEXPRESS"
    ./database/instalar.ps1 -Servidor "localhost,1433" -Usuario sa   # pide la contraseña
#>
param(
    [string]$Servidor = "(localdb)\MSSQLLocalDB",
    [string]$Usuario,
    [switch]$Recrear
)
$ErrorActionPreference = "Stop"

# -b: termina con error si falla; -I: QUOTED_IDENTIFIER; -C: acepta el certificado local; -f: scripts en UTF-8
$opciones = @("-S", $Servidor, "-b", "-I", "-C", "-f", "65001")
if ($Usuario) { $opciones += @("-U", $Usuario) } else { $opciones += "-E" }
if ($Usuario -and -not $env:SQLCMDPASSWORD) {
    $clave = Read-Host "Contraseña de $Usuario" -AsSecureString
    $env:SQLCMDPASSWORD = [System.Net.NetworkCredential]::new("", $clave).Password
}

if ($Recrear) {
    Write-Host "Borrando OsmiozEntradas..."
    sqlcmd @opciones -Q "IF DB_ID(N'OsmiozEntradas') IS NOT NULL BEGIN ALTER DATABASE OsmiozEntradas SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE OsmiozEntradas; END"
    if ($LASTEXITCODE -ne 0) { throw "No se pudo borrar la base." }
}

foreach ($script in Get-ChildItem -Path $PSScriptRoot -Filter "0*.sql" | Sort-Object Name) {
    Write-Host "Ejecutando $($script.Name)..."
    sqlcmd @opciones -i $script.FullName
    if ($LASTEXITCODE -ne 0) { throw "Falló $($script.Name)." }
}
Write-Host "Base OsmiozEntradas lista en $Servidor."

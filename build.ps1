$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet run --project Tests -c Release
if ($LASTEXITCODE) {throw 'Tests failed'}
dotnet publish Client -c Release -o out/web
if ($LASTEXITCODE) {throw 'Client failed'}
dotnet publish Windows -c Release -r win-x64 --self-contained true -o out/windows
if ($LASTEXITCODE) {throw 'Windows failed'}
if (!$env:UVR_PASS) {throw 'Set UVR_PASS for APK signing'}
python Android/package.py
if ($LASTEXITCODE) {throw 'Android failed'}

@echo off
setlocal
pwsh -ExecutionPolicy Bypass -File "%~dp0start-host.ps1" -HostName APIGateway
endlocal
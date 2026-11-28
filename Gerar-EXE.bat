@echo off
chcp 65001 >nul
title OpenRGB Accent Sync
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Compilar.ps1" -OutFile "%~dp0OpenRGB-Accent-Sync.exe" -Standalone

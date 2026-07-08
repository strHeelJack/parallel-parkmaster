@echo off
title ParallelParkmaster's ParkMania
powershell.exe -ExecutionPolicy Bypass -NoProfile -File "%~dp0Start-ExpertParkmaster.ps1"
if errorlevel 1 pause
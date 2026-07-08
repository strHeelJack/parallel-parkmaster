# Linked launcher — canonical script is one folder up in the project root.
& (Join-Path (Split-Path $PSScriptRoot -Parent) "Start-ExpertParkmaster.ps1")
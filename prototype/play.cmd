@echo off
rem PROTOTYPE: builds the game, imports its sounds and pictures, and hosts a Raid at once.
cd /d "%~dp0.."
call dotnet build || exit /b 1
call godot --headless --path . --import
call godot --path . -- --host

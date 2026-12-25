@echo off
if not exist "%~dp0Jogo\ABYSSAL.exe" (
  echo A pasta Jogo nao foi encontrada ao lado deste arquivo.
  echo Extraia o ZIP inteiro antes de abrir.
  pause
  exit /b 1
)
start "" "%~dp0Jogo\ABYSSAL.exe"

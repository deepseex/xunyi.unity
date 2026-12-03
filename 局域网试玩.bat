@echo off
chcp 65001 >nul
title 寻遗 · 局域网试玩服务器
cd /d "%~dp0"

echo ============================================
echo   寻遗 · 局域网试玩
echo   1) 保持本窗口开启
echo   2) 手机连同一个 Wi-Fi
echo   3) 手机浏览器打开下面这个地址
echo ============================================
echo.

for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr /c:"IPv4"') do (
    for /f "tokens=* delims= " %%b in ("%%a") do echo     http://%%b:8000/
)

echo.
echo   按 Ctrl+C 结束
echo.
python -m http.server 8000 --directory "Builds\WebGL"
pause

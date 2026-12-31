@echo off
rem backupフォルダーのファイルをSuitoのデータフォルダーに戻す。
rem ※このファイルの文字コードはShift_JISです。UTF-8で保存すると文字化けします。
setlocal
set "SRC=%~dp0backup"
set "DST=%APPDATA%\Cladophlebis\Suito"

echo Suito のデータをバックアップから元に戻します。
echo   コピー元: "%SRC%"
echo   コピー先: "%DST%"
echo.

"%SystemRoot%\System32\tasklist.exe" /FI "IMAGENAME eq Suito.exe" 2>nul | "%SystemRoot%\System32\find.exe" /I "Suito.exe" >nul
if not errorlevel 1 goto RUNNING
if not exist "%SRC%\suito.db" goto NOSRC

for %%F in ("%SRC%\suito.db") do echo   コピー元の suito.db の更新日時: %%~tF
if exist "%DST%\suito.db" for %%F in ("%DST%\suito.db") do echo   コピー先の suito.db の更新日時: %%~tF
echo.
echo コピー先の同じ名前のファイルは上書きされます。
echo 中止するときは Ctrl+C を押すか、このウィンドウを閉じてください。
pause

if not exist "%DST%\" mkdir "%DST%"
copy /Y "%SRC%\*" "%DST%\"
if errorlevel 1 goto FAILED
echo.
echo 元に戻しました。
pause
exit /b 0

:RUNNING
echo Suito が起動中です。終了してからやり直してください。
pause
exit /b 1

:NOSRC
echo コピー元に suito.db がありません。何もせずに終了します。
pause
exit /b 1

:FAILED
echo.
echo コピーに失敗しました。
pause
exit /b 1

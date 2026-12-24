@echo off
setlocal
cd /d "%~dp0"
if exist Restored (
  echo Move or rename the existing Restored folder before running again.
  pause
  exit /b 1
)
mkdir Restored || goto failed
copy /b parts\part-aa+parts\part-ab+parts\part-ac+parts\part-ad+parts\part-ae+parts\part-af+parts\part-ag+parts\part-ah+parts\part-ai+parts\part-aj+parts\part-ak+parts\part-al+parts\part-am+parts\part-an+parts\part-ao+parts\part-ap+parts\part-aq+parts\part-ar+parts\part-as+parts\part-at+parts\part-au+parts\part-av+parts\part-aw+parts\part-ax Restored\builds.tar.xz >nul || goto failed
certutil -hashfile Restored\builds.tar.xz SHA256 | findstr /i "59049cf830be4b870f13b15f728ec8329b534ab52b2d15e3570951d976152db8" >nul || goto failed
tar.exe -xf Restored\builds.tar.xz -C Restored || goto failed
for %%V in (Win Win2) do (
  robocopy Restored\Win3 Restored\%%V /E /R:1 /W:1 /XF README.txt objects.txt "Southern Expedition.pck" Southern.dll >nul
  if errorlevel 8 goto failed
)
del Restored\builds.tar.xz
echo Ready. Open Win for v1, Win2 for v2, or Win3 for v3.
start "" explorer.exe "%CD%\Restored"
exit /b 0
:failed
echo Restore failed. Check that all 24 parts are present and Windows tar is installed.
pause
exit /b 1

:: Builds the binary on the server for CI

:: Set paths
:: set PATH=%PATH%;C:\Windows\Microsoft.NET\Framework\v4.0.30319\
:: set PATH=%PATH%;C:\Program Files (x86)\Git\bin\
:: set PATH=%PATH%;C:\Program Files (x86)\NSIS
:: set PATH=%PATH%;C:\Program Files\7-Zip\

:flashdevelop

:: Extract version from HEAD
call SetVersion.bat

:: Build the main solution and run tests
msbuild FlashDevelop.sln /p:Configuration=Release+Tests /p:Platform="x64" /t:Rebuild %MSBuildLogger%

:: Check for build errors
if %errorlevel% neq 0 goto :error

if "%AppVeyorCI%" neq "" powershell.exe -file ci\tests.ps1

:: Check for build errors
if %errorlevel% neq 0 goto :error

:: Build the main solution and run tests
msbuild FlashDevelop.sln /p:Configuration=Release+Tests /p:Platform="x86" /t:Rebuild %MSBuildLogger%

:: Check for build errors
if %errorlevel% neq 0 goto :error

if "%AppVeyorCI%" neq "" powershell.exe -file ci\tests.ps1

:: Check for build errors
if %errorlevel% neq 0 goto :error

git clean -xfd FlashDevelop\Bin\Debug

:: Extract version from HEAD
call SetVersion.bat

nuget restore FlashDevelop.sln

:: Build the solutions
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform="Any CPU" /t:Rebuild
ping -n 5 127.0.0.1 > nul
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform=x86 /t:Rebuild

:: Check for build errors
if %errorlevel% neq 0 goto :error

:: Remove files after build
del "FlashDevelop\Bin/Debug\System.*" /Q
del "FlashDevelop\Bin/Debug\Microsoft.*" /Q
del "FlashDevelop\Bin/Debug\Mono.CSharp.*" /Q

:: Bundle a lean Flex SDK so the installer ships a working mxmlc out of the box
:: (FLEX_HOME env var overrides the source; skipped automatically when missing)
:: Only lib + frameworks\libs + frameworks\rsls + flex-sdk-description.xml are bundled:
:: projects, locale, samples, themes, javascript and license files are not needed to compile
if not defined FLEX_HOME set "FLEX_HOME=C:\FLEXSDK-4.16.1"
if exist "%FLEX_HOME%\lib\mxmlc.jar" (
    robocopy "%FLEX_HOME%\lib" "FlashDevelop\Bin\Debug\Tools\flexsdk\lib" /E /NFL /NDL /NJH /NJS
    robocopy "%FLEX_HOME%\frameworks" "FlashDevelop\Bin\Debug\Tools\flexsdk\frameworks" /E /XD projects locale samples themes javascript /NFL /NDL /NJH /NJS
    copy /y "%FLEX_HOME%\flex-sdk-description.xml" "FlashDevelop\Bin\Debug\Tools\flexsdk\" > nul
    :: Strip license/notice/doc leftovers from the bundled SDK (not needed to compile)
    del /q "FlashDevelop\Bin\Debug\Tools\flexsdk\lib\external\*LICENSE*" "FlashDevelop\Bin\Debug\Tools\flexsdk\lib\external\*NOTICE*" "FlashDevelop\Bin\Debug\Tools\flexsdk\lib\external\README.*" > nul 2>&1
    for /d %%d in ("FlashDevelop\Bin\Debug\Tools\flexsdk\lib\external\*-LICENSES" "FlashDevelop\Bin\Debug\Tools\flexsdk\lib\external\*-LICENSE" "FlashDevelop\Bin\Debug\Tools\flexsdk\lib\external\*-NOTICES") do rmdir /s /q "%%d" > nul 2>&1
    :: Drop mxmlc localized message bundles (mxmlc_xx.jar) - only the default mxmlc.jar is used
    del /q "FlashDevelop\Bin\Debug\Tools\flexsdk\lib\mxmlc_*.jar" > nul 2>&1
) else (
    echo FLEX SDK source not found at %FLEX_HOME%, skipping bundling
)

:: Create the installer
makensis FlashDevelop\Installer\Installer.nsi

:: Check for nsis errors
if %errorlevel% neq 0 goto :error

:: Create the archive
7z a -tzip FlashDevelop\Installer\Binary\FlashDevelop.zip .\FlashDevelop\Bin\Debug\* -xr!.empty

:: Check for 7zip errors
if %errorlevel% neq 0 goto :error

:haxedevelop

:: Reset bin files
git clean -xfd FlashDevelop\Bin\Debug

:: Remove unnecessary files
rd "FlashDevelop\Bin\Debug\Tools\flexpmd" /s /q
rd "FlashDevelop\Bin\Debug\Tools\flexlibs\frameworks\libs\player" /s /q
for /d %%G in ("FlashDevelop\Bin\Debug\Projects\*ActionScript 3*") do rd /s /q "%%~G"
del "FlashDevelop\Bin\Debug\StartPage\images\*.*" /q

:: Copy distro files
xcopy Distros\HaxeDevelop /s /e /y

:: Check for build errors
if %errorlevel% neq 0 goto :error

:: Extract version from HEAD
call SetVersion.bat

:: Build the solutions
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform="Any CPU" /t:Rebuild
ping -n 5 127.0.0.1 > nul
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform=x86 /t:Rebuild

:: Check for build errors
if %errorlevel% neq 0 goto :error

:: Remove files after build
del "FlashDevelop\Bin\Debug\Plugins\CodeAnalyzer.dll" /q
del "FlashDevelop\Bin/Debug\System.*" /Q
del "FlashDevelop\Bin/Debug\Microsoft.*" /Q
del "FlashDevelop\Bin/Debug\Mono.CSharp.*" /Q

:: Rename binaries
ren FlashDevelop\Bin\Debug\FlashDevelop.exe HaxeDevelop.exe
ren FlashDevelop\Bin\Debug\FlashDevelop64.exe HaxeDevelop64.exe
ren FlashDevelop\Bin\Debug\FlashDevelop.exe.config HaxeDevelop.exe.config
ren FlashDevelop\Bin\Debug\FlashDevelop64.exe.config HaxeDevelop64.exe.config

:: Check for build errors
if %errorlevel% neq 0 goto :error

:: Create the installer
makensis FlashDevelop\Installer\Installer.nsi

:: Check for nsis errors
if %errorlevel% neq 0 goto :error

:: Create the archive
7z a -tzip FlashDevelop\Installer\Binary\HaxeDevelop.zip .\FlashDevelop\Bin\Debug\* -xr!.empty

:: Done
exit 0

:error
exit -1
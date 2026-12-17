@echo off
if not exist output\dew mkdir output\dew
call "%ProgramFiles%\Microsoft Visual Studio\18\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /nologo /EHsc /O2 /utf-8 /std:c++17 Tools\Art\Hanbok\FaceLab\dew.cpp /Fo:output\dew\dew.obj /Fe:output\dew\dew.exe

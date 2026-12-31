@echo off
rem Builds LCKMapMaker.exe with the C# compiler Windows already has.
setlocal
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /nowarn:1690,0675 /target:winexe /optimize+ /main:LckMapMaker.Program /out:..\LCKMapMaker.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /resource:shared\switch.dll,switch.dll MapCore.cs Gta4.cs MapMaker.cs Prop6.cs PropMod.cs shared\CarCore.cs shared\Pics.cs shared\Scene.cs

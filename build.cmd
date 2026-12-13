@echo off
rem Windows ile gelen .NET Framework derleyicisi yeterli; ek kurulum gerekmez.
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /out:"%~dp0CornerPeek.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "%~dp0CornerPeek.cs"

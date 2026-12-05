#!/bin/sh
set -e
mcs -sdk:4.5 -target:winexe -out:dist/AnimationViewer.exe -win32icon:logo.ico -resource:logo.ico,logo.ico -resource:logo.png,logo.png -resource:CHANGELOG.txt,CHANGELOG.txt -r:Microsoft.CSharp.dll -r:System.Windows.Forms.dll -r:System.Core.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll App.cs

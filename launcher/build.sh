#!/bin/sh
# Makes ../BBL-Launcher.exe and ../launcher.txt (its version and checksum, so that launchers out there renew themselves). Needs only Windows.
cd "$(dirname "$0")" && /c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe -nologo -codepage:65001 -optimize -platform:anycpu -target:winexe -out:../BBL-Launcher.exe -win32icon:icon.ico -win32manifest:app.manifest \
  -resource:back.jpg,back.jpg -resource:logo.png,logo.png -resource:../fonts/Block-ExtraBold.ttf,Block-ExtraBold.ttf \
  -r:System.Web.Extensions.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll Launcher.cs &&
printf '%s\n%s\n' "$(sed -n 's/.*const int Version = \([0-9]*\).*/\1/p' Launcher.cs)" "$(sha256sum ../BBL-Launcher.exe | cut -d' ' -f1)" > ../launcher.txt

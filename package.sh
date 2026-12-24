set -e
. ./env
python3 source/Pack.py
mono "$CSC" -target:winexe -platform:x64 -optimize+ -win32icon:source/Rms.ico -out:output/RMS_Bridge_4.2.0_Beta1_Windows_x64.exe -r:System.Core,System.Windows.Forms,System.IO.Compression -resource:output/RMS_Bridge_4.2.0_Beta1_Windows_x64.zip,Portable.zip source/Start.cs

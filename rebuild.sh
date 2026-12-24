#!/bin/bash
set -eu
mkdir -p dist qa/run output
cp pack/{RmsEngine.dll,Rms41.dll,RmsStudio.dll,RMSBridge.exe.config,THIRD_PARTY.txt} dist/
. ./env
bash compile.sh
bash test.sh
bash package.sh
mono "$CSC" -out:qa/UnpackTest.exe qa/UnpackTest.cs
mono qa/UnpackTest.exe output/RMS_Bridge_4.2.0_Beta1_Windows_x64.exe

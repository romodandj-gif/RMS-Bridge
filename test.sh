set -e
. ./env
gcc -fPIC -shared qa/bench.c -o qa/run/libTestEngine.so -lm
cp dist/{RMSBridge.exe,RmsStudio.dll,RmsGrid.dll} qa/run
printf '%s\n' '<configuration><dllmap dll="RmsEngine.dll" target="libTestEngine.so"/></configuration>' > qa/run/RMSBridge.exe.config
mono "$CSC" -out:qa/run/Test.exe -r:dist/RmsGrid.dll,System.Drawing qa/Test.cs
cd qa/run
export LD_LIBRARY_PATH="$PWD:$LD_LIBRARY_PATH"
mono Test.exe

set -e
. ./env
mono "$CSC" -target:library -platform:x64 -optimize+ -out:dist/RmsGrid.dll -r:System.Core,System.Xml,System.Xml.Linq,System.Drawing,System.Windows.Forms -resource:qa/Sample.xml,SampleXml -resource:source/Guide.txt,Guide source/{Fusion,Grid,UI}.cs
mono "$CSC" -out:qa/Link.exe -r:"$CE" source/Link.cs
mono qa/Link.exe
python3 source/version.py
for file in dist/RmsGrid.dll dist/RMSBridge.exe; do
  echo "Checking $file"
  mono --compile-all "$file"
done

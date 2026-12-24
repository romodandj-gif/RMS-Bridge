import zipfile,pathlib,shutil
from pathlib import Path
root=Path('dist')
out=Path('output')
out.mkdir(exist_ok=True)
for fn in ['README_RU.txt','README_EN.txt','README_UK.txt']:
 src=(Path('pack')/fn).read_text(encoding='utf-8-sig').replace('4.1.0','4.2.0 Beta 1')
 pre={'README_RU.txt':'Сначала открой START_RU.txt. Ниже справка по основным функциям Bridge.','README_EN.txt':'Pause and select the grid step above the waveform. Click to snap, hold Alt to bypass. H sets a Hot Cue at the cursor. MixMeister export is experimental. Use copies of your MP3s.','README_UK.txt':'На паузі вибери крок над хвилею та клацни між лініями. Alt вимикає прив’язку для цього кліку. H ставить Hot Cue на курсорі. Експорт у MixMeister експериментальний. Перевіряй на копіях MP3.'}[fn]
 if fn=='README_EN.txt':
  src=src[:src.index('Run the downloaded')]+'Extract all files and run RMSBridge.exe inside RMS_Bridge_4.2.0_Beta1. Requires .NET Framework 4.8. Unsigned test build. No administrator rights needed.\n\n'+src[src.index('Choose Язык'):]
 if fn=='README_UK.txt':
  src=src.replace('RMS_Bridge_4.2.0 Beta 1','RMS_Bridge_4.2.0_Beta1')
 (root/fn).write_text((pre+'\n\n'+src).replace('\n','\r\n'),encoding='utf-8-sig')
(root/'START_RU.txt').write_text(Path('docs/START_RU.txt').read_text().replace('\n','\r\n'),encoding='utf-8-sig')
with zipfile.ZipFile(out/'RMS_Bridge_4.2.0_Beta1_Windows_x64.zip','w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as z:
 for f in sorted(root.iterdir()):z.write(f,'RMS_Bridge_4.2.0_Beta1/'+f.name)

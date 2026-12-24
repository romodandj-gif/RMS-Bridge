from pathlib import Path
from struct import pack
file=Path('dist/RMSBridge.exe')
data=file.read_bytes()
a=data.index('VS_VERSION_INFO\0'.encode('utf-16-le'))
fixedInfo=data.index(pack('<I',0xfeef04bd),a)
assert fixedInfo-a<55
old=pack('<IIII',0x40001,0,0x40001,0)
new=pack('<IIII',0x40002,0,0x40002,0)
head=data[:fixedInfo]
tail=data[fixedInfo:]
assert tail[8:24]==old and tail.count('4.1.0.0'.encode('utf-16-le'))==2
tail=tail.replace(old,new,1).replace('4.1.0.0'.encode('utf-16-le'),'4.2.0.0'.encode('utf-16-le'))
file.write_bytes(head+tail)

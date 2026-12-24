// RMS Bridge / Fusion, preview. Only playlist data is read. No writes to audio files or MXM caches.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Romodan.Preview {
 internal sealed class Song {
  internal string Path;
  internal double Bpm, Duration, Offset;
  internal byte[] Key;
  internal List<double> Anchors=new List<double>();
  internal List<Cue> Cues=new List<Cue>();
  internal double? Lead {
   get {
    double measure=240000.0/Bpm;
    if(Anchors.Count==0 || Anchors[0]<measure) return null;
    return Math.Round(Anchors[0]-Math.Floor(Anchors[0]/measure)*measure,6,MidpointRounding.AwayFromZero);
   }
  }
  internal IEnumerable<double> Bars() {
   if(Lead.HasValue)yield return Lead.Value;
   foreach(double v in Anchors)yield return v;
  }
  internal bool Inside(double ms) {return ms>=0 && Fusion.Us(ms)<Fusion.Us(Duration);}
 }
 internal sealed class Cue {
  internal int Slot;
  internal double Ms;
  internal string Source;
 }
 internal static class Fusion {
  static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
  static double Num(XElement x,string field) {
   var n=double.Parse((string)x.Attribute(field)??"",NumberStyles.Float,Inv);
   if(double.IsInfinity(n)||double.IsNaN(n))throw new InvalidDataException(field);
   return n;
  }
  internal static int Us(double ms) {return checked((int)Math.Floor(ms*1000.0+0.5));}
  static string Dec(double n){return n.ToString("0.######",Inv);}
  internal static List<Song> Parse(byte[] xml) {
   var settings=new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null, MaxCharactersInDocument=67108864 };
   XElement root;
   using(var buf=new MemoryStream(xml))
   using(var reader=XmlReader.Create(buf,settings))root=XElement.Load(reader);
   if(root.Name!="RMS_BITGRID" || (string)root.Attribute("VERSION")!="3" || (string)root.Attribute("TIMEBASE")!="DECODED_MS")
    throw new InvalidDataException("Нужен проект RMS Bridge XML 3.0.");
   var songs=new List<Song>();
   foreach(var x in root.Elements("TRACK")){
    var s=new Song();
    s.Path=((string)x.Attribute("PATH")??"").Replace('/','\\');
    if(!Regex.IsMatch(s.Path,@"^[a-zA-Z]:\\") || s.Path.Length>259 ||
       s.Path.Substring(3).Split('\\').Any(n=>n.Length==0||n.IndexOfAny(Path.GetInvalidFileNameChars())>=0||n.EndsWith(".")||n.EndsWith(" ")||
        Regex.IsMatch(n,@"^(?:con|prn|aux|nul|com[1-9]|lpt[1-9])(?:\.|$)|[\u0085\u2028\u2029]",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)) ||
       !s.Path.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)||
       !String.Equals(s.Path.Substring(s.Path.LastIndexOf('\\')+1),(string)x.Attribute("FILE"),StringComparison.OrdinalIgnoreCase))
     throw new InvalidDataException("Проверь локальный путь к MP3 для трека "+(songs.Count+1)+".");
    s.Bpm=Num(x,"BPM");s.Duration=Num(x,"DURATION_MS");s.Offset=x.Attribute("OFFSET_MS")==null?0:Num(x,"OFFSET_MS");
    if(s.Bpm<55||s.Bpm>240||s.Duration>1200000||s.Duration<0.001||Math.Abs(s.Offset)>300)
     throw new InvalidDataException("Проверь темп и длину трека "+(songs.Count+1)+".");
    string id=(string)x.Attribute("MPEG_SHA256")??(string)x.Attribute("SHA256")??"";
    // Surrogate for the unknown internal MixMeister catalogue ID.
    s.Key=Regex.IsMatch(id,@"\A[0-9A-Fa-f]{64}\z")?Enumerable.Range(0,16).Select(i=>Convert.ToByte(id.Substring(2*i,2),16)).ToArray():Guid.NewGuid().ToByteArray();
    foreach(var point in x.Elements("POINT")){
     double ms=Num(point,"MS");
     if(!s.Inside(ms)||s.Anchors.Count>=100||(s.Anchors.Count>0&&ms-s.Anchors.Last()<59.999999))
      throw new InvalidDataException("Некорректные опоры в "+s.Path);
     s.Anchors.Add(ms);
    }
    foreach(var c in x.Elements("HOTCUE")){
     double ms=Num(c,"MS");
     if(!s.Inside(ms))throw new InvalidDataException("Проверь время Hot Cue в "+s.Path);
     s.Cues.Add(new Cue {Slot=(int)c.Attribute("SLOT"),Ms=ms,Source="RMS"});
    }
    foreach(var c in x.Elements("ENTRY").Elements("CUE_V2")){
     int i=(int?)c.Attribute("HOTCUE")??-1;
     if(i>=0&&i<=7)s.Cues.Add(new Cue{Slot=i+1,Ms=Num(c,"START")-s.Offset,Source="Traktor"});
    }
    if(s.Cues.Any(c=>c.Slot<1||c.Slot>8)||s.Cues.GroupBy(c=>c.Slot).Any(group=>group.Count()>1))
     throw new InvalidDataException("Проверь номера Hot Cue в "+s.Path);
    s.Cues.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
    songs.Add(s);
   }
   if(songs.Count<1 || songs.Count>500)throw new InvalidDataException("Выбери от 1 до 500 треков.");
   return songs;
  }

  static void Chunk(BinaryWriter w,string id,Action body){
   w.Write(Encoding.ASCII.GetBytes(id));var f=w.BaseStream;
   long size=f.Position;w.Write(0);body();long end=f.Position;
   f.Position=size;w.Write(checked((int)(end-size-4)));f.Position=end;if((end&1)!=0)w.Write((byte)0);
  }
  static void Group(BinaryWriter w,string tag,Action body){
   Chunk(w,"LIST",delegate{w.Write(Encoding.ASCII.GetBytes(tag));body();});
  }
  static void Ints(BinaryWriter w,params int[] a){foreach(int i in a)w.Write(i);}
  static void Text(BinaryWriter w,string tag,string value){
   Chunk(w,tag,delegate{w.Write(Encoding.Unicode.GetBytes(value+"\0"));});
  }
  static void Mark(BinaryWriter w,int type,double ms,int value=0,int edited=0){
   Chunk(w,"TRKM",delegate{Ints(w,0x10020,type,Us(ms),0,edited,value,0,0);});
  }
  static void Stop(BinaryWriter w,Song s){
   Chunk(w,"TRKS",delegate{Ints(w,32,1,0,0,Us(s.Duration),0,0,0);});
  }
  static void Item(BinaryWriter w,Song s,bool labels){
   Group(w,"TRKI",delegate{
    Chunk(w,"TRKH",delegate{
     Ints(w,56,0);w.Write(s.Key);Ints(w,Us(s.Bpm),0,0x10002,0x120001,0,1,-2,0);
    });
    Text(w,"TRKF",s.Path);Text(w,"TRSO","Simple Crossfade");
    Group(w,"TKTM",delegate{
     Chunk(w,"TKTH",delegate{Ints(w,(int)Math.Floor(240000000.0/s.Bpm+0.5),0);});
     foreach(double x in s.Bars())Mark(w,0x10000000,x);
     Stop(w,s);
    });
    Group(w,"TKEL",delegate{});
    Group(w,"TKLY",delegate{
     Mark(w,1,0);
     var events=s.Bars().Select(x=>new KeyValuePair<double,bool>(x,false)).ToList();
     if(labels)foreach(Cue c in s.Cues)if(s.Inside(c.Ms))events.Add(new KeyValuePair<double,bool>(c.Ms,true));
     foreach(var m in events.OrderBy(p=>p.Key))Mark(w,m.Value?0x08000000:0x10000000,m.Key,0,m.Value?1:0);
     Mark(w,2,s.Duration);Stop(w,s);
     Mark(w,0x02000000,0,BitConverter.ToInt32(BitConverter.GetBytes((float)s.Bpm),0));
    });
   });
  }
  internal static byte[] Mmp(List<Song> rows,bool labels){
   using(var buffer=new MemoryStream())
   using(var w=new BinaryWriter(buffer)){
    Chunk(w,"RIFF",delegate{
     w.Write(Encoding.ASCII.GetBytes("MXMP"));
     Group(w,"TRKL",delegate{foreach(Song s in rows)Item(w,s,labels);});
     Group(w,"GLBL",delegate{Chunk(w,"GBIN",delegate{Ints(w,8,0);});});
     Chunk(w,"MMVR",delegate{Ints(w,12,0x70000,0x20000);});
    });
    w.Flush();return buffer.ToArray();
   }
  }
  internal static string Hash(byte[] data){
   using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();
  }
  internal static void Test(){
   using(var input=typeof(Fusion).Assembly.GetManifestResourceStream("SampleXml"))
   using(var ms=new MemoryStream()){
    input.CopyTo(ms);var songs=Parse(ms.ToArray());
    if(Hash(Mmp(songs,false))!="4ba265e0ddac4ca195147d665bc07570139b0b611bc9d6a52c36d7892003f99a"||
       Hash(Mmp(songs,true))!="bfe11028fdd49eda822c48ec4a621f2dc48ce9e13af2810b4c211225f3c50fec")
     throw new InvalidDataException("Тест MMP не пройден. Воспользуйся HTML-версией.");
   }
  }
  static void Put(string dir,string file,byte[] data){
   using(var f=new FileStream(Path.Combine(dir,file),FileMode.CreateNew,FileAccess.Write))f.Write(data,0,data.Length);
  }
  static void Add(StringBuilder b,int no,string kind,int slot,double pos,Song s,string source){
   b.AppendLine(String.Join(";",new[]{no.ToString(Inv),kind,slot.ToString(Inv),Dec(pos),Dec(pos+s.Offset),source,s.Inside(pos)?"yes":"no"}));
  }
  internal static string Save(string parent,List<Song> songs,byte[] xml){
   string token=Guid.NewGuid().ToString("N").Substring(0,8);
   string folder=Path.Combine(parent,"RMS_Fusion_"+DateTime.Now.ToString("yyyyMMdd_HHmmss",Inv)+"_"+token);
   string tmp=folder+"_incomplete";
   var tracks=new StringBuilder("track;path;bpm;duration_ms;offset_traktor_ms\r\n");
   var marks=new StringBuilder("track;kind;index;decoded_ms;traktor_ms;source;mmp_position\r\n");
   var list=new StringBuilder("#EXTM3U\r\n");
   int no=0;
   foreach(Song s in songs){
    no++;list.AppendLine(s.Path);
    tracks.AppendLine(no+";\""+s.Path+"\";"+Dec(s.Bpm)+";"+Dec(s.Duration)+";"+Dec(s.Offset));
    if(s.Lead.HasValue)Add(marks,no,"BAR",0,s.Lead.Value,s,"Calculated");
    int i=0;
    foreach(double a in s.Anchors)Add(marks,no,"GRID",++i,a,s,"RMS");
    foreach(Cue c in s.Cues)Add(marks,no,"HOTCUE",c.Slot,c.Ms,s,c.Source);
   }
   byte[] grid=Mmp(songs,false),cues=Mmp(songs,true);
   Directory.CreateDirectory(tmp);
   Put(tmp,"01_Grid.mmp",grid);
   Put(tmp,"02_Cues_TEST.mmp",cues);
   Put(tmp,"Project.xml",xml);
   Put(tmp,"Tracks.csv",Encoding.UTF8.GetBytes("\uFEFF"+tracks));
   Put(tmp,"Markers.csv",Encoding.UTF8.GetBytes("\uFEFF"+marks));
   Put(tmp,"Playlist.m3u",Encoding.UTF8.GetBytes(list.ToString()));
   using(var reader=new StreamReader(typeof(Fusion).Assembly.GetManifestResourceStream("Guide"),Encoding.UTF8))
    Put(tmp,"Readme.txt",Encoding.UTF8.GetBytes("\uFEFF"+reader.ReadToEnd().TrimStart('\uFEFF')));
   Directory.Move(tmp,folder);
   return folder;
  }
 }
}

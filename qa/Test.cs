using System;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Romodan.Preview;
class Test{
 const BindingFlags flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
 static void Main(){
  var assembly=Assembly.LoadFrom("RMSBridge.exe");
  var add=typeof(Editor).Assembly;var grid=add.GetType("Romodan.Preview.Grid");var f=add.GetType("Romodan.Preview.Fusion");
  grid.GetMethod("Test",flags).Invoke(null,null);f.GetMethod("Test",flags).Invoke(null,null);
  byte[] x=File.ReadAllBytes("../Sample.xml");
  var songs=f.GetMethod("Parse",flags).Invoke(null,new object[]{x});
  string path=(string)f.GetMethod("Save",flags).Invoke(null,new object[]{".",songs,x});
  Console.WriteLine("MMP saved "+path);
  File.WriteAllText("output.txt",path);
  var d=new double[136];d[8]=120000;d[9]=16250;d[10]=6000;d[16]=2;d[36]=16250;d[37]=32845;
  int total=0;
  var division=typeof(Editor).GetField("Division",flags);
  foreach(double bpm in new double[]{55,85,125,128,138,173.5,240}){
   d[11]=bpm;
   foreach(int q in new int[]{1,2,4,8}){
    division.SetValue(null,q);
    double step=60000/bpm/q;
    var all=new List<double>();
    for(int idx=0;idx<2;idx++){
     double anchor=d[36+idx],lower=idx==0?0:anchor,upper=idx==0?d[37]:d[8];
     for(int i=-5000;i<=5000;i++){
      double time=Math.Round(anchor+i*step,6,MidpointRounding.AwayFromZero);
      if(time>=lower&&time<upper)all.Add(time);
     }
    }
    for(int k=0;k<250;k++){
     double cursor=k*7559.7912%120000;
     double best=all.Aggregate((u,v)=>Math.Abs(v-cursor)<Math.Abs(u-cursor)-1e-6?v:u);
     double result=Editor.Quantize(cursor,d,false,false);
     Assert(Math.Abs(best-result)<1e-5,"snap "+cursor+" "+best+" "+result);
     Assert(result==Editor.Quantize(result,d,false,false),"idempotence");
     Assert(cursor==Editor.Quantize(cursor,d,true,false),"playing");
     Assert(cursor==Editor.Quantize(cursor,d,false,true),"alt");
     total++;
    }
   }
  }
  division.SetValue(null,0); Assert(117.1==Editor.Quantize(117.1,d,false,false),"off");
  d[16]=0;division.SetValue(null,4);Assert(504.2==Editor.Quantize(504.2,d,false,false),"no anchors");
  Console.WriteLine(total+" positions, alt, playing, idempotence, off, unanchored OK");
  // Exercise the compiled front end in an offscreen bitmap with a test backend.
  var core=assembly.GetType("Rms.Engine");
  var engine=Activator.CreateInstance(core,true);
  var studio=assembly.GetType("Rms.Studio");
  var ui=Activator.CreateInstance(studio,flags,null,new object[]{engine},null);
  var run=core.GetMethod("Run",flags);
  var cmd=assembly.GetType("Rms.Cmd");
  var state=(double[])core.GetField("D",flags).GetValue(engine);
  foreach(int q in new[]{0,1,2,4,8}){
   division.SetValue(null,q);
   using(var b=new Bitmap(1440,860))
   using(var graphics=Graphics.FromImage(b)){
    studio.GetMethod("Render",flags).Invoke(ui,new object[]{graphics,1440,860,1f});
    b.Save("main"+q+".png",ImageFormat.Png);
   }
  }
  foreach(var size in new[]{new Size(1260,730),new Size(1366,768),new Size(1440,900),new Size(1920,1080),new Size(1024,680)}) {
   using(var b=new Bitmap(size.Width,size.Height))using(var graphics=Graphics.FromImage(b)) {
    studio.GetMethod("Render",flags).Invoke(ui,new object[]{graphics,size.Width,size.Height,1f});
    var boxes=(System.Collections.IEnumerable)studio.GetField("Targets",flags).GetValue(ui);
    var buttons=new List<KeyValuePair<int,Rectangle>>();
    foreach(var hit in boxes){
     var tp=hit.GetType();int op=Convert.ToInt32(tp.GetField("Op",flags).GetValue(hit));
     var box=(Rectangle)tp.GetField("Box",flags).GetValue(hit);
     buttons.Add(new KeyValuePair<int,Rectangle>(op,box));
    }
    Assert(buttons.Count(k=>k.Key==115 || (k.Key>=120&&k.Key<=124))==6,"button count");
    foreach(var pair in buttons.Where(k=>k.Key==115||(k.Key>=120&&k.Key<=124))){
     var r=pair.Value;
     Assert(buttons.All(k=>k.Key==pair.Key||!k.Value.IntersectsWith(r)),"Button collision "+size+" "+pair.Key+" "+r);
     object h=studio.GetMethod("At",flags).Invoke(ui,new object[]{r.Left+r.Width/2,r.Top+r.Height/2});
     Assert(Convert.ToInt32(h.GetType().GetField("Op",flags).GetValue(h))==pair.Key,"wrong hit");
    }
    if(size.Width==1260)b.Save("compact.png",ImageFormat.Png);
   }
  }
  Console.WriteLine("All six toolbar targets hit at 5 window sizes.");
  double seekPos=Editor.Quantize(12937,state,false,false);
  run.Invoke(engine,new object[]{Enum.Parse(cmd,"Seek"),0,seekPos,null});
  run.Invoke(engine,new object[]{Enum.Parse(cmd,"Hot"),-1,0.0,null});
  Assert(state[20]==12937.5,"hot cue");
  Console.WriteLine("Studio.Render in 5 modes and Seek/Hot calls with fixture passed.");
  ((IDisposable)ui).Dispose();
 }
}

using System;
using System.IO;
namespace Romodan.Preview {
 internal static class Grid {
  // Each section resets at its anchor. Earlier beat divisions are extrapolated for intros.
  internal static double Nearest(double pos,double duration,double bpm,double[] points,int division,int offset=0,int count=-1){
   if(count<0)count=points.Length-offset;
   if(division==0||points.Length==0||bpm<=0||duration<=0)return pos;
   double step=60000.0/bpm/division,best=pos,distance=double.PositiveInfinity;
   for(int i=0;i<count;i++){
    double p=points[offset+i],low=i==0?0:p,high=i+1<count?points[offset+i+1]:duration;
    double lo=Math.Ceiling((low-p-1e-6)/step),hi=Math.Ceiling((high-p-1e-6)/step)-1;
    double near=Math.Floor((pos-p)/step);
    for(int j=0;j<2;j++){
     double k=Math.Min(hi,Math.Max(lo,near+j));
     double x=Math.Round(p+k*step,6,MidpointRounding.AwayFromZero);
     if(x<low||x>=high||x>=duration)continue;
     double d=Math.Abs(pos-x);
     if(d<distance-1e-6){distance=d;best=x;}
    }
   }
   return best;
  }
  internal static void Test(){
   double[] pts={16250,32845};int[] steps={0,1,2,4,8};double[] wanted={12937,12750,13000,12875,12937.5};
   for(int i=0;i<steps.Length;i++)
    if(Nearest(12937,120000,120,pts,steps[i])!=wanted[i])throw new InvalidDataException("Ошибка проверки Snap.");
   if(Nearest(22679.3736,120000,55,pts,1)!=22795.454545)throw new InvalidDataException("Section regression");
   if(Nearest(32831,120000,120,pts,4)!=32845)throw new InvalidDataException("Ошибка второй опоры Snap.");
  }
 }
}

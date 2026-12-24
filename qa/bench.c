// Test-only fixture. The data are visual min/max levels and positions, no audio.
#include <string.h>
#include <math.h>
static double pos=16250, hot=7200.5;
int bridgeRun(int cmd,int i,double v,void *text){if(cmd==22)pos=v;if(cmd==25)hot=pos;return 0;}
const char *bridgeString(int idx,int track,int *n){const char*s=idx==3?"RMS  /  Snap test.mp3":"";*n=strlen(s);return s;}
int bridgeRead(double*d,int n){
 memset(d,0,sizeof(double)*n);
 d[0]=1;d[7]=1;d[8]=120000;d[9]=pos;d[10]=6000;d[11]=120;d[16]=2;d[18]=1;d[20]=hot;d[28]=1;
 d[36]=16250;d[37]=32845;return 4;
}
int bridgeRow(int i,double*d){double v[]={1,1,0,0,120000,120,0,2,1,0};memcpy(d,v,sizeof(v));return 1;}
int bridgeWave(double start,double len,int n,float*d){
 for(int i=0;i<n;i++){
  double sec=(start+i*len/n)*.001;
  double v=sec<16.25?0.11:0.76;
  d[3*i]=v*(.6+.23*cos(30*sec)+.17*sin(879*sec));
  d[3*i+1]=v*(.37+.1*sin(713*sec));
  d[3*i+2]=v*(.4+.2*cos(111*sec));
 }
 return 1;
}
int bridgeBeats(double f,double t,int bars,double*d,int n){
 int j=0;for(int k=0;k<2;k++)for(double v=k?32845:16250;v<(k?120000:32845)&&j<n&&v<=t;v+=bars?2000:500)if(v>=f)d[j++]=v;
 return j;
}

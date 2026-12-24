using System;
using System.Drawing;
using System.Reflection;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;
[assembly:AssemblyTitle("RMS Bridge · Snap & Fusion")]
[assembly:AssemblyVersion("4.2.0.0")]
[assembly:AssemblyCompany("Romodan Music Space")]
namespace Romodan.Preview {
 public static class Editor {
  public static string Version(string text){return text.Replace("4.1.0","4.2.0 Beta 1");}
  public const string Title="RMS Bridge 4.2.0 Beta 1";
  internal static int Division=4;
  static bool Valid(double[] a) {
   return a!=null && a.Length>=37 && a[16]>=1 && a[16]<=a.Length-36 && a[8]>0 && a[8]<=1200000 && a[11]>=1 && a[11]<=1000;
  }
  public static double Quantize(double ms,double[] a,bool resume,bool free){
   if(resume||free||Division==0||!Valid(a))return ms;
   return Grid.Nearest(ms,a[8],a[11],a,Division,36,(int)a[16]);
  }
  public static double Pointer(double ms,double[] a,bool resume){
   if(Division==0||resume||!Valid(a))return ms;
   return Quantize(ms,a,false,(Control.ModifierKeys&Keys.Alt)!=0);
  }
  // Invoked in the existing graphics transform, under the main beat, cue and cursor overlays.
  public static void Ruler(Graphics g, Rectangle frame, bool overview, double[] a){
   if(overview||Division==0||frame.Width<1||frame.Height<26||!Valid(a)||!(a[10]>0))return;
   int n=(int)a[16],step=Division;
   double span=a[10],from=a[9]-span*0.5,to=from+span,beat=60000.0/a[11];
   while(step>1 && beat*frame.Width/span/step<5.0)step/=2;
   if(beat*frame.Width/span<3.0)return;
   double tick=beat/step;
   using(var line=new Pen(Color.FromArgb(74,133,178,196)))
   using(var mid=new Pen(Color.FromArgb(116,136,200,207)))
   using(var back=new Pen(Color.FromArgb(154,143,171,228)))
   using(var minor=new Pen(Color.FromArgb(58,131,165,219)))
   using(var notch=new Pen(Color.FromArgb(196,137,220,217))){
    for(int i=0;i<n;i++){
     double p=a[36+i],lo=Math.Max(from,i==0?0:p),hi=Math.Min(to,i+1<n?a[37+i]:a[8]);
     if(!(lo<hi)||p<0||p>a[8])continue;
     int first=(int)Math.Ceiling((lo-p-1e-6)/tick);
     int end=(int)Math.Ceiling((hi-p-1e-6)/tick);
     for(int k=first;k<end;k++){
      bool before=i==0&&k<0,whole=k%step==0,half=(2*k)%step==0;
      if(whole&&!before)continue;
      int x=frame.Left+(int)Math.Round((p+k*tick-from)*frame.Width/span);
      if(x<frame.Left||x>=frame.Right)continue;
      g.DrawLine(before?(whole?back:minor):(half?mid:line),x,frame.Top+19,x,frame.Bottom-1);
      g.DrawLine(before?back:notch,x,frame.Bottom-1,x,frame.Bottom-(whole?10:half?7:4));
     }
    }
   }
  }
  static AddOn tools;
  internal static readonly int[] Options={0,1,2,4,8};
  public static bool Dispatch(int op){
   if(op!=115&&(op<120||op>124))return false;
   if(tools!=null)tools.Handle(op);return true;
  }
  public static bool Chosen(int i){return Options[i]==Division;}
  public static string Label(int i){return i==0?"Off":i==1?"1":"1/"+Options[i];}
  public static Rectangle StepBox(Rectangle detail,int index){
   int w=Math.Max(35,Math.Min(54,(detail.Width-600-16)/5));
   int x=detail.Left+(detail.Width+234-335-(w*5+16))/2;
   return new Rectangle(x+index*(w+4),detail.Top-42,w,35);
  }
  public static Rectangle FusionBox(int width){
   return new Rectangle(width-946,12,187,41);
  }
  public static void Attach(Form form){
   tools=new AddOn(form);tools.Install();
   form.FormClosed+=delegate{tools=null;};
  }
 }
 internal sealed class AddOn {
  static readonly BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  static readonly BindingFlags ClassFlags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
  readonly Form form;readonly object engine;readonly Type cmd;
  readonly MenuItem snap=new MenuItem("Snap");
  readonly int[] steps={0,1,2,4,8};
  readonly string prefs=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"snap-42.ini");
  static object Field(object o,string name){return o.GetType().GetField(name,Instance).GetValue(o);}
  internal AddOn(Form target){form=target;engine=Field(form,"e");cmd=engine.GetType().Assembly.GetType("Rms.Cmd",true);}
  object Command(string n){return Enum.Parse(cmd,n);}
  int Lang(){
   var items=form.Menu.MenuItems[2].MenuItems;
   for(int i=0;i<items.Count;i++)if(items[i].Checked)return i;
   return 0;
  }
  string T(string ru,string en,string uk){int i=Lang();return i==1?en:i==2?uk:ru;}
  void Report(Exception e){MessageBox.Show(form,e.GetBaseException().Message,Editor.Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  internal void Handle(int op){
   try{if(op==115)Export();else SetStep(Editor.Options[op-120],true);}
   catch(Exception ex){Report(ex);}
  }
  internal void Install(){
   var export=new MenuItem("MixMeister Fusion");
   export.Click+=delegate{try{Export();}catch(Exception ex){Report(ex);}};
   foreach(int d in steps){
    int step=d;
    var entry=new MenuItem();
    entry.RadioCheck=true;
    entry.Click+=delegate{SetStep(step,true);};
    snap.MenuItems.Add(entry);
   }
   snap.MenuItems.Add("-");
   snap.MenuItems.Add("Snap",delegate{try{SnapNow();}catch(Exception ex){Report(ex);}});
   snap.MenuItems.Add("?",delegate{MessageBox.Show(form,T(
    "Поставь трек на паузу. Выбери шаг в долях бита и щёлкни по волне. H поставит Hot Cue в позицию курсора. Alt при отпускании мыши позволяет поставить курсор вручную.\r\n\r\nВ начале трека голубые линии рассчитаны по первой опоре. При мелком масштабе видна только часть линий. Для увеличения масштаба крути колесо мыши.",
    "Pause the track, choose a beat division and click the waveform. H places a Hot Cue at the cursor. Hold Alt on release for free positioning.\r\n\r\nBlue lines before the first anchor are extrapolated. Zoom in with the wheel for finer subdivisions.",
    "Призупини трек, вибери крок у частках біта й клацни на хвилі. H додасть Hot Cue на курсорі. Утримуй Alt, коли відпускаєш кнопку миші, для ручного вибору позиції.\r\n\r\nБлакитні лінії до першої опори розраховано за темпом. Збільш масштаб коліщатком для дрібних поділок."),Editor.Title);});
   form.Menu.MenuItems.Add(snap);form.Menu.MenuItems.Add(export);
   foreach(MenuItem item in form.Menu.MenuItems[2].MenuItems)
    item.Click+=delegate{SetStep(Editor.Division,false);};
   int selected=4;
   try{int d;if(File.Exists(prefs)&&int.TryParse(File.ReadAllText(prefs),out d)&&steps.Contains(d))selected=d;}catch(IOException){}catch(UnauthorizedAccessException){}
   SetStep(selected,false);
  }
  void SetStep(int d,bool save){
   Editor.Division=d;string off=T("Выкл","Off","Вимк");
   snap.Text="Snap · "+(d==0?off:d==1?"1":"1/"+d);
   for(int i=0;i<steps.Length;i++){
    int step=steps[i];var item=snap.MenuItems[i];item.Checked=step==d;
    item.Text=step==0?off:step==1?T("1 бит","1 beat","1 біт"):"1/"+step+T(" бита"," beat"," біта");
   }
   snap.MenuItems[6].Text=T("Привязать курсор сейчас","Snap cursor now","Прив’язати курсор зараз");
   snap.MenuItems[6].Enabled=d!=0;
   snap.MenuItems[7].Text=T("Как пользоваться","How to use Snap","Як користуватися");
   if(save){
    try{File.WriteAllText(prefs,d.ToString(CultureInfo.InvariantCulture));}
    catch(IOException){}catch(UnauthorizedAccessException){}
   }
   form.Invalidate();
  }
  void SnapNow(){
   if((bool)Field(engine,"Playing")||!(bool)Field(engine,"Ready"))return;
   var d=(double[])Field(engine,"D");
   double v=Editor.Quantize(d[9],d,false,false);
   if(Math.Abs(d[9]-v)<1e-6)return;
   engine.GetType().GetMethod("Run",Instance).Invoke(engine,new object[]{Command("Seek"),0,v,null});
   form.Invalidate();
  }
  void Export(){
   int count=(int)Field(engine,"ExportXml");
   if(count<1)throw new InvalidOperationException("Отметь галочками готовые треки в очереди RMS Bridge.");
   if(count<(int)Field(engine,"Selected"))throw new InvalidOperationException("Дождись окончания анализа или сними галочки с неготовых треков.");
   Type type=engine.GetType();
   // Use the same project serializer as Ctrl+S, without marking the working document saved.
   int size=(int)type.GetMethod("Call",ClassFlags).Invoke(null,new object[]{Command("Export"),0,0.0,"MixMeister"});
   var xml=(byte[])type.GetMethod("Raw",ClassFlags).Invoke(null,new object[]{2,0});
   if(xml==null||size!=xml.Length||size==0)throw new InvalidDataException("Движок не вернул полный проект.");
   var rows=Fusion.Parse(xml);
   if(rows.Count!=count)throw new InvalidDataException("Проверь выбор треков. Движок вернул другой размер очереди.");
   var missing=rows.FirstOrDefault(x=>!File.Exists(x.Path));
   if(missing!=null)throw new FileNotFoundException("Не найден MP3. Перезагрузи трек из его текущей папки.\r\n"+missing.Path);
   string summary="Выбрано треков — "+rows.Count+". Опор — "+rows.Sum(x=>x.Anchors.Count)+". Hot Cue — "+rows.Sum(x=>x.Cues.Count)+".\r\n";
   if(rows.Any(x=>x.Anchors.Count==0))summary+="Есть треки без опор сетки.\r\n";
   if(rows.Any(x=>x.Lead.HasValue))summary+="Для вступлений будет рассчитана дополнительная опора такта 4/4.\r\n";
   if(rows.Any(x=>x.Cues.Any(c=>!x.Inside(c.Ms))))summary+="Время за пределами трека останется только в CSV и XML.\r\n";
   summary+="\r\nБудет создана новая папка с двумя пробными MMP, XML, M3U и таблицами CSV. MP3 остаются на месте. В MMP используются пути к ним.\r\n\r\nПроверяй на копиях MP3. Fusion может изменить сетку или пропустить метки. Сначала открой 01_Grid.mmp, затем 02_Cues_TEST.mmp. Продолжить?";
   if(MessageBox.Show(form,summary,Editor.Title,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
   using(var dlg=new FolderBrowserDialog()){
    dlg.Description="Выбери, где создать новую папку RMS_Fusion";dlg.ShowNewFolderButton=true;
    if(dlg.ShowDialog(form)!=DialogResult.OK)return;
    string path=Fusion.Save(dlg.SelectedPath,rows,xml);
    MessageBox.Show(form,"Экспорт завершён.\r\n"+path+"\r\n\r\nНачни с 01_Grid.mmp.",Editor.Title,MessageBoxButtons.OK,MessageBoxIcon.Information);
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName=path, UseShellExecute=true,Verb="open" });
   }
  }
 }
}

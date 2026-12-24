using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;

[assembly:AssemblyTitle("RMS Bridge 4.2.0 Beta 1 — Portable")]
[assembly:AssemblyCompany("Romodan Music Space")]
[assembly:AssemblyProduct("RMS Bridge")]
[assembly:AssemblyVersion("4.2.0.0")]
[assembly:AssemblyFileVersion("4.2.0.0")]
internal static class Portable {
 const string Caption="RMS Bridge 4.2.0 Beta 1";
 const string Folder="RMS_Bridge_4.2.0_Beta1";
 static readonly string[] files={"RMSBridge.exe","RMSBridge.exe.config","Rms41.dll","RmsEngine.dll","RmsStudio.dll","RmsGrid.dll","START_RU.txt","THIRD_PARTY.txt","README_EN.txt","README_UK.txt","README_RU.txt"};
 internal static string Unpack(string parent){
  string folder=Path.Combine(parent,Folder);
  if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("Эта папка уже существует. Для запуска открой RMSBridge.exe в ней или выбери другую папку.");
  string temp=Path.Combine(parent,Folder+"_partial_"+Guid.NewGuid().ToString("N").Substring(0,8));
  using(var stream=typeof(Portable).Assembly.GetManifestResourceStream("Portable.zip"))
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
   if(zip.Entries.Count!=files.Length||files.Any(name=>zip.GetEntry(Folder+"/"+name)==null))throw new InvalidDataException("Неполный комплект.");
   Directory.CreateDirectory(temp);
   foreach(string name in files){
    var entry=zip.GetEntry(Folder+"/"+name);
    using(Stream source=entry.Open())
    using(var output=new FileStream(Path.Combine(temp,name),FileMode.CreateNew,FileAccess.Write)){
     source.CopyTo(output);
     if(output.Length!=entry.Length)throw new InvalidDataException(name);
    }
   }
  }
  Directory.Move(temp,folder);
  return folder;
 }
 [STAThread] static int Main(){
  Application.EnableVisualStyles();
  string parent=AppDomain.CurrentDomain.BaseDirectory;
  try {
   while(true){
    string folder=Path.Combine(parent,Folder);
    if(!Directory.Exists(folder)&&!File.Exists(folder)){
     var answer=MessageBox.Show("Распаковать RMS Bridge и запустить программу?\r\n\r\n"+folder+"\r\n\r\nДа — распаковать и открыть.\r\nНет — выбрать другую папку.\r\nОтмена — выйти.",Caption,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
     if(answer==DialogResult.Cancel)return 0;
     if(answer==DialogResult.Yes){
      string path=Unpack(parent);
      Process.Start(new ProcessStartInfo(Path.Combine(path,"RMSBridge.exe")){UseShellExecute=false,WorkingDirectory=path});
      return 0;
     }
    }
    else {
     if(MessageBox.Show("Папка уже есть. Для обычного запуска открой RMSBridge.exe в ней.\r\n\r\n"+folder+"\r\n\r\nВыбрать другое место для новой копии?",Caption,MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return 0;
    }
    using(var location=new FolderBrowserDialog()){
     location.Description="Выбери, где создать отдельную папку RMS Bridge";
     if(location.ShowDialog()!=DialogResult.OK)return 0;
     parent=location.SelectedPath;
    }
   }
  }catch(Exception ex){
   MessageBox.Show(ex.GetBaseException().Message+"\r\n\r\nМожно распаковать ZIP вручную в отдельную папку и открыть RMSBridge.exe.",Caption,MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;
  }
 }
}

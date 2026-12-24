using System;
using System.IO;
using System.Linq;
using System.Reflection;
class UnpackTest {
 static void Main(string[] args){
  string root=Path.Combine("qa","проверка папки "+Guid.NewGuid().ToString("N").Substring(0,8));Directory.CreateDirectory(root);
  Assembly app=Assembly.LoadFrom(args[0]);
  var unpack=app.GetType("Portable").GetMethod("Unpack",BindingFlags.NonPublic|BindingFlags.Static);
  string path=(string)unpack.Invoke(null,new object[]{root});
  foreach(string f in Directory.GetFiles("dist")){
   if(!File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(Path.Combine(path,Path.GetFileName(f)))))throw new Exception("Mismatch "+f);
  }
  try{unpack.Invoke(null,new object[]{root});throw new Exception("Overwrite");}catch(TargetInvocationException ex){if(!(ex.InnerException is IOException))throw;}
  Console.WriteLine("Portable unpack + 11 file comparisons + duplicate protection OK");
 }
}

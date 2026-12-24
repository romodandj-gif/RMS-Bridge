// Link the 4.1.0 desktop UI in this release and the newly compiled 4.2 extension at build time.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class LinkRms {
 static ModuleDefinition ui,extension;
 static TypeDefinition T(string name){return ui.GetType("Rms."+name);}
 static FieldDefinition Field(string t,string f){return T(t).Fields.Single(v=>v.Name==f);}
 static MethodDefinition Method(string t,string n){return T(t).Methods.Single(m=>m.Name==n);}
 static MethodReference Feature(string name){return ui.ImportReference(extension.GetType("Romodan.Preview.Editor").Methods.Single(m=>m.Name==name));}
 static void After(MethodDefinition method,Instruction at,params Instruction[] list) {
  var il=method.Body.GetILProcessor();
  foreach(Instruction i in list){il.InsertAfter(at,i);at=i;}
 }
 static bool Call(Instruction i,string type,string member){
  var m=i.Operand as MethodReference;return m!=null&&m.DeclaringType.FullName==type&&m.Name==member;
 }
 static void Main(){
  string input="pack/RMSBridge.exe";
  using(var sha=SHA256.Create()){
   if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(input))).Replace("-","").ToLowerInvariant()!="6eb929de55c50592f2f61944e4288d5877d8d189079bbb9970d61e05d4a23f02")
    throw new InvalidDataException("Expected original RMS Bridge 4.1.0");
  }
  ui=ModuleDefinition.ReadModule(input);
  extension=ModuleDefinition.ReadModule("dist/RmsGrid.dll");
  var main=ui.EntryPoint;
  var attach=main.Body.Instructions.Single(i=>Call(i,"Bridge41.Panel41","Attach"));
  if(attach.Previous.OpCode!=OpCodes.Dup||attach.Next.OpCode!=OpCodes.Stloc_0)throw new InvalidDataException();
  After(main,attach,Instruction.Create(OpCodes.Dup),Instruction.Create(OpCodes.Call,Feature("Attach")));
  var scrub=Method("MainWindow","Scrub");
  var target=scrub.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stloc_1);
  if(scrub.Body.Variables[1].VariableType.FullName!="System.Double")throw new InvalidDataException();
  After(scrub,target,
   Instruction.Create(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Field("MainWindow","e")),
   Instruction.Create(OpCodes.Ldfld,Field("Engine","D")),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Field("MainWindow","resume")),
   Instruction.Create(OpCodes.Call,Feature("Pointer")),Instruction.Create(OpCodes.Stloc_1));
  var wave=Method("Studio","Wave");
  var drawn=wave.Body.Instructions.Single(i=>Call(i,"System.Drawing.Graphics","set_SmoothingMode")&&i.Next.OpCode==OpCodes.Ldarg_2);
  After(wave,drawn,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Field("Studio","g")),Instruction.Create(OpCodes.Ldarg_1),
    Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Field("Studio","E")),
    Instruction.Create(OpCodes.Ldfld,Field("Engine","D")),Instruction.Create(OpCodes.Call,Feature("Ruler")));
  var brand=Method("Studio","Brand");
  var first=brand.Body.Instructions.First(i=>Call(i,"Rms.Studio","Btn"));
  var btn=Method("Studio","Btn");
  After(brand,first,
    Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Field("Studio","W")),
    Instruction.Create(OpCodes.Call,Feature("FusionBox")),Instruction.Create(OpCodes.Ldc_I4,115),
    Instruction.Create(OpCodes.Ldstr,"MixMeister Fusion"),Instruction.Create(OpCodes.Ldc_I4,0x55edc4),
    Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Ldstr,""),Instruction.Create(OpCodes.Ldc_I4_0),
    Instruction.Create(OpCodes.Ldc_R8,0.0),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Ldc_I4,14),
    Instruction.Create(OpCodes.Call,btn));
  var deck=Method("Studio","Deck");
  var last=deck.Body.Instructions.Last(i=>Call(i,"Rms.Studio","Wave"));
  for(int i=4;i>=0;i--){
   After(deck,last,
    Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Field("Studio","Detail")),
    Instruction.Create(OpCodes.Ldc_I4,i),Instruction.Create(OpCodes.Call,Feature("StepBox")),
    Instruction.Create(OpCodes.Ldc_I4,120+i),Instruction.Create(OpCodes.Ldc_I4,i),Instruction.Create(OpCodes.Call,Feature("Label")),
    Instruction.Create(OpCodes.Ldc_I4,0x55edc4),Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Ldstr,""),
    Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Ldc_R8,0.0),Instruction.Create(OpCodes.Ldc_I4,i),
    Instruction.Create(OpCodes.Call,Feature("Chosen")),Instruction.Create(OpCodes.Ldc_I4,13),Instruction.Create(OpCodes.Call,btn));
  }
  var act=Method("MainWindow","Act");
  var start=act.Body.Instructions.First();var emit=act.Body.GetILProcessor();
  emit.InsertBefore(start,Instruction.Create(OpCodes.Ldarg_1));
  emit.InsertBefore(start,Instruction.Create(OpCodes.Call,Feature("Dispatch")));
  emit.InsertBefore(start,Instruction.Create(OpCodes.Brfalse,start));
  emit.InsertBefore(start,Instruction.Create(OpCodes.Ret));
  ui.Assembly.Name.Version=new Version(4,2,0,0);
  var a=ui.Assembly.CustomAttributes.Single(c=>c.AttributeType.Name=="AssemblyFileVersionAttribute");
  a.ConstructorArguments[0]=new CustomAttributeArgument(ui.TypeSystem.String,"4.2.0.0");
  foreach(var type in ui.GetTypes())
   foreach(var fn in type.Methods.Where(m=>m.HasBody))
    foreach(var v in fn.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr)){
     string line=(string)v.Operand;
     if(line=="4.1.0")v.Operand="4.2.0";
     if(line=="RMS Bridge 4.1.0")v.Operand="RMS Bridge 4.2.0 Beta 1";
    }
  var help=ui.GetTypes().SelectMany(t=>t.Methods).Single(m=>m.HasBody&&m.Body.Instructions.Any(i=>i.OpCode==OpCodes.Ldstr && ((string)i.Operand).StartsWith("RMS Bridge 4.1.0    ·")));
  var key=help.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldstr && ((string)i.Operand).StartsWith("RMS Bridge 4.1.0    ·"));
  if(!Call(key.Next,"Bridge41.Panel41","TextFor"))throw new InvalidDataException("Help text");
  After(help,key.Next,Instruction.Create(OpCodes.Call,Feature("Version")));
  ui.Mvid=Guid.NewGuid();
  ui.Write("dist/RMSBridge.exe");
 }
}

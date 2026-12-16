using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
[assembly:AssemblyVersion("@NUM@")]
[assembly:AssemblyFileVersion("@NUM@")]
[assembly:AssemblyTitle("@TITLE@ Setup")]
class Setup {
 static string Title="@TITLE@";
 static string PF=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 static string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string Root=Path.Combine(@BASE@,@"@HOME@");
 static string L(string s){
  int i=Array.IndexOf("ko en ja zh es pt de fr".Split(' '),System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
  return s.Split('|')[i<0?1:i];
 }
 static string Hash(Stream s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
 static void Unpack(string dir){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload")){
   if(Hash(s)!="@DIGEST@")throw new InvalidDataException("SHA-256");
   s.Position=0;
   using(var z=new ZipArchive(s,ZipArchiveMode.Read)){
    foreach(var f in z.Entries){
     var p=Path.GetFullPath(Path.Combine(dir,f.FullName));
     if(!p.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||f.FullName.Contains(":"))throw new InvalidDataException(f.FullName);
     Directory.CreateDirectory(Path.GetDirectoryName(p));
     using(var o=new FileStream(p,FileMode.CreateNew,FileAccess.Write))using(var input=f.Open())input.CopyTo(o);
     using(var a=f.Open())using(var b=File.OpenRead(p))if(Hash(a)!=Hash(b))throw new IOException(p);
    }
   }
  }
 }
 static void Run(string file,string args,string dir){
  using(var p=Process.Start(new ProcessStartInfo(file,args){WorkingDirectory=dir,UseShellExecute=false})){
   p.WaitForExit();if(p.ExitCode!=0)throw new IOException(file+" ("+p.ExitCode+")"+@LOG@);
  }
 }
 @EXTRA@
 [STAThread] static int Main(string[] args){
  bool test=args.Length==1&&args[0]=="--verify";
  string dir=null;
  try{
   if(!test && !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
    using(var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath){UseShellExecute=true,Verb="runas"})){
      p.WaitForExit();return p.ExitCode;
    }
   }
   bool ok;
   using(var gate=new Mutex(true,@"Local\@ID@.Setup",out ok)){
    if(!ok)throw new IOException(Title);
    if(!test && MessageBox.Show(L("설치 또는 업데이트|Install or update|インストール・更新|安装或更新|Instalar o actualizar|Instalar ou atualizar|Installieren oder aktualisieren|Installer ou mettre à jour")+"\n\n"+Root+"\n\n"+L("@HINT@"),Title,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 2;
    dir=Path.Combine(test?Path.GetTempPath():PF,"@ID@.Setup."+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    Unpack(dir);
    if(test)return 0;
    @INSTALL@
    if(!File.Exists(Path.Combine(Root,@"@CHECK@")))throw new IOException(Root);
    @FINISH@
    return 0;
   }
  }catch(Exception ex){if(!test)MessageBox.Show(ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);else Console.Error.WriteLine(ex);return 1;}
  finally{if(dir!=null)try{Directory.Delete(dir,true);}catch{}}
 }
}

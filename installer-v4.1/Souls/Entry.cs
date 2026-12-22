using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Souls {
 internal partial class MainWin {
  public void Preview(string[] args){
   targets=Store.Detect();java=Store.FindJava();hw=Hardware.Read();Txt("Server").Text="Abyssal Souls";
   Txt("Check").Text="Catálogo assinado";Populate(null);
   if(args.Contains("--tl")){
    var sample=new Target("tl","TLauncher",@"C:\Jogos\Minecraft\versions\Abyssal-Souls"){
     Executable=@"C:\Jogos\TLauncher\TLauncher.exe",LauncherRoot=@"C:\Jogos\Minecraft",Versions=@"C:\Jogos\Minecraft\versions"};
    Adopt(sample);
   }
   if(args.Contains("--complete"))Finish(current,"");
   grid.Measure(new Size(1000,738));grid.Arrange(new Rect(0,0,1000,738));grid.UpdateLayout();
   var bitmap=new RenderTargetBitmap(1000,738,96,96,PixelFormats.Pbgra32);bitmap.Render(grid);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bitmap));
   using(var f=File.Create(args.Contains("--complete")?"complete.png":args.Contains("--tl")?"tl.png":"preview.png"))enc.Save(f);
  }
  [STAThread]
  public static int Main(string[] args){
   bool test=args.Contains("--preview");
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   try{
    var app=new Application();var win=new MainWin(test);
    if(test)win.Preview(args);else app.Run(win);
    return 0;
   }catch(Exception ex){if(test)File.WriteAllText("preview-error.txt",ex.ToString());else MessageBox.Show(ex.Message,"Abyssal Souls");return 1;}
  }
 }
}

using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
namespace Souls {
 public static class LowSpec {
  public static void Apply(string path) {
   string p=Store.Under(Store.Root(path),"options.txt");
   if(!File.Exists(p))throw new IOException("Abra o Minecraft uma vez para gerar options.txt.");
   var values=new Dictionary<string,string>{
    {"renderDistance","6"},{"simulationDistance","5"},{"entityDistanceScaling","0.65"},
    {"graphicsMode","0"},{"biomeBlendRadius","0"},{"renderClouds","\"false\""},
    {"maxFps","60"},{"mipmapLevels","2"},{"entityShadows","false"},{"particles","1"}};
   var lines=new List<string>();
   foreach(var line in File.ReadAllLines(p,new UTF8Encoding(false,true))){
    int i=line.IndexOf(':');
    if(i<0||!values.ContainsKey(line.Substring(0,i)))lines.Add(line);
   }
   foreach(var pair in values)lines.Add(pair.Key+":"+pair.Value);
   string stage=p+"."+Guid.NewGuid().ToString("N")+".tmp";
   string copy=p+".antes-leve-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".bak";
   try{
    File.WriteAllLines(stage,lines,new UTF8Encoding(false));
    File.Replace(stage,p,copy);
   } finally { if(File.Exists(stage))File.Delete(stage); }
  }
 }
}

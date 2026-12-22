using System;
using System.Management;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace Souls {
 public class Hardware {
  public int Memory,Threads,Level,Ram;
  public string Gpu="GPU não identificada";
  public static Hardware Read() {
   var h=new Hardware{Threads=Environment.ProcessorCount};
   try{
    using(var m=new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
    using(var results=m.Get())foreach(ManagementObject o in results)h.Memory=(int)Math.Round(Convert.ToDouble(o["TotalPhysicalMemory"])/1073741824.0);
    using(var m=new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
    using(var results=m.Get())foreach(ManagementObject o in results){
     var name=Convert.ToString(o["Name"]);
     if(!String.IsNullOrWhiteSpace(name)&&!name.Contains("Microsoft"))h.Gpu=name;
     if(Regex.IsMatch(name,"GeForce|Radeon RX|Intel.*Arc",RegexOptions.IgnoreCase))break;
    }
   }catch{}
   return h.Decide();
  }
  public Hardware Decide(){
   Ram=Memory<=0?4096:Memory<=6?3072:Memory<=8?4096:Memory<=12?5120:Memory<=16?6144:8192;
   bool dedicated=Regex.IsMatch(Gpu,"GeForce|Radeon.*RX|Intel.*Arc",RegexOptions.IgnoreCase);
   bool high=Regex.IsMatch(Gpu,@"RTX [345]\d[789]\d|RX [679][89]\d\d",RegexOptions.IgnoreCase);
   Level=Memory<=8||Threads<=4?0:Memory<=12||Threads<=6||!dedicated?1:Memory>=24&&Threads>=12&&high?3:2;
   return this;
  }
 }
 public static class Tuning {
  public static readonly string[] Names={"Mínimo","Leve","Equilibrado","Ultra"};
  public static readonly int[] Chunks={5,8,12,16};
  public static string Update(string source,int level){
   if(level<0||level>3)throw new ArgumentOutOfRangeException("level");
   var values=new Dictionary<string,string>{
    {"renderDistance",Chunks[level].ToString()},{"simulationDistance",new[]{"5","5","6","8"}[level]},
    {"entityDistanceScaling",new[]{"0.5","0.65","0.85","1.0"}[level]},
    {"graphicsMode",level<2?"0":"1"},{"biomeBlendRadius",new[]{"0","1","2","3"}[level]},
    {"renderClouds",level<2?"\"false\"":"\"true\""},{"maxFps",new[]{"45","60","100","144"}[level]},
    {"mipmapLevels",new[]{"0","2","3","4"}[level]},{"entityShadows",level<2?"false":"true"},{"particles",level<2?"1":"0"}};
   var lines=Regex.Split(source,"\r?\n").Where(l=>l.Length>0&&!values.ContainsKey(l.Split(':')[0])).ToList();
   lines.AddRange(values.Select(p=>p.Key+":"+p.Value));return String.Join("\n",lines)+"\n";
  }
  public static string Distance(string s,int level){
   s=Regex.Replace(s,@"(?m)^([ \t]*enableRendering\s*=\s*)(?:true|false)\b",m=>m.Groups[1].Value+(level==3?"true":"false"));
   return Regex.Replace(s,@"(?m)^([ \t]*lodChunkRenderDistanceRadius\s*=\s*)\d+\b",m=>m.Groups[1].Value+(level==3?"96":"64"));
  }
 }
}

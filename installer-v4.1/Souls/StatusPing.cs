using System;
using System.IO;
using System.Text;
using System.Net.Sockets;
namespace Souls {
 public static class StatusPing {
  public class Status { public Population players{get;set;} }
  public class Population { public int online{get;set;} public int max{get;set;} }
  static int ReadInt(Stream input){
   int n=0;
   for(int i=0;i<5;i++){int c=input.ReadByte();if(c<0)throw new EndOfStreamException();n|=(c&127)<<(7*i);if(c<128)return n;}
   throw new InvalidDataException();
  }
  public static string Fetch(){
   try{
    using(var c=new TcpClient()){
     c.SendTimeout=c.ReceiveTimeout=3500;
     var x=c.BeginConnect("103.88.233.73",41002,null,null);
     if(!x.AsyncWaitHandle.WaitOne(3000))return "";
     c.EndConnect(x);
     var host=Encoding.UTF8.GetBytes("abyssalsouls.minecrafthost.com.br");
     using(var s=c.GetStream()){
      var h=new byte[]{(byte)(host.Length+7),0,255,5,(byte)host.Length};
      s.Write(h,0,h.Length);s.Write(host,0,host.Length);s.Write(new byte[]{160,42,1,1,0},0,5);
      int size=ReadInt(s);if(size<3||size>1048576||ReadInt(s)!=0)return "";
      int len=ReadInt(s);if(len<=0||len>size)return "";
      byte[] data=new byte[len];int pos=0;
      while(pos<len){int n=s.Read(data,pos,len-pos);if(n<=0)return "";pos+=n;}
      var p=Store.Json().Deserialize<Status>(Encoding.UTF8.GetString(data)).players;
      if(p!=null&&p.max>0&&p.online>=0)return p.online+" / "+p.max;
     }
    }
   }catch{}
   return "";
  }
 }
}
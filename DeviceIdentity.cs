using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Xml;
using System.Xml.Linq;
namespace CoreyNet;
public record Advertisement(string Server,string Location);
public static class DeviceIdentity {
 public static void Classify(Device d){
  string s=(d.Model+" "+d.Hostname+" "+d.Advertised).ToLowerInvariant();
  string v=d.Vendor.ToLowerInvariant();
  bool Has(params string[] values)=>values.Any(x=>s.Contains(x,StringComparison.Ordinal));
  string type=Has("mxa920","mxa910","mxa925","mxa710","mxa310")?"Microphone":Has("p300","tesira","dmp 64","dmp64","dmp 128","dmp128","core 24f","core 110f","core-24f","core-110f","core8flex","core 8 flex")?"Audio DSP":Has("ipcp","rmc4","cp4n","dmps","mc4-r")?"AV control processor":Has("m4250","m4300","m4350","catalyst","c1300")?"Network switch":Has("nav e 1","mxnet enc","encoder","enc-01")?"Encoder (inferred)":Has("nav sd","mxnet dec","decoder","dec-01")?"Decoder (inferred)":Has("shield android tv","shield tv","shieldandroidtv","nvidia shield")?"Media player":Has("thermostat","nest thermostat")?"Thermostat":Has("doorbell")?"Doorbell":Has("easyip","onvif","network camera","ip camera","ptz camera")?"Camera":Has("router","readyshare","rs300","r7000","internetgatewaydevice")?"Router":Has("smart tv","aquos","roku tv","bravia")?"TV":Has("android_")?"Android device (inferred)":Has("windows","workstation")?"Computer (inferred)":"";
  if(type==""&&v.Contains("nvidia")&&Has("android"))type="Media player (inferred)";
  if(type==""&&v.Contains("sharp")&&Has("upnp"))type="TV (inferred)";
  if(type==""&&v.Contains("nest labs"))type="Smart home (inferred)";
  if(type==""&&v.Contains("espressif"))type="IoT (inferred)";
  if(type==""&&v.Contains("ai-link"))type="Networked device (inferred)";
  d.DeviceType=type;
  if(d.Model==""){foreach(var model in new[]{"MXA920","MXA910","MXA925","MXA710","MXA310","P300","Core 24f","Core 110f","Core 8 Flex","M4250","M4300","M4350","RS300","SHIELD TV","EasyIP 30","Tesira X400","IPCP Pro","RMC4"})if(Has(model.ToLowerInvariant())){d.Model=model+" (inferred)";break;}}
 }
 // Accept only a literal HTTP address advertised by the very same on-subnet peer.
 // No redirects, credentials, proxy, or off-subnet traffic; bound to the selected NIC.
 public static async Task<(string Model,string Type)> Describe(string ip,Advertisement ad,Adapter a,CancellationToken ct){
  try{
   if(!Uri.TryCreate(ad.Location,UriKind.Absolute,out var uri)||uri.Scheme!="http"||uri.UserInfo!=""||!IPAddress.TryParse(uri.Host,out var host)||!host.Equals(IPAddress.Parse(ip))||(Net.Num(ip)&Net.Num(a.Mask))!=(Net.Num(a.IP)&Net.Num(a.Mask)))return ("","");
   using var handler=new SocketsHttpHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false,Credentials=null,ConnectCallback=async(context,token)=>{var socket=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp);try{socket.Bind(new IPEndPoint(IPAddress.Parse(a.IP),0));await socket.ConnectAsync(new IPEndPoint(host,context.DnsEndPoint.Port),token);return new NetworkStream(socket,true);}catch{socket.Dispose();throw;}}};
   using var client=new HttpClient(handler);using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(1800);using var response=await client.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,timeout.Token);if(!response.IsSuccessStatusCode||response.Content.Headers.ContentLength>65536)return ("","");using var input=await response.Content.ReadAsStreamAsync(timeout.Token);using var buffer=new System.IO.MemoryStream();var bytes=new byte[4096];while(true){int n=await input.ReadAsync(bytes.AsMemory(),timeout.Token);if(n==0)break;if(buffer.Length+n>65536)return ("","");buffer.Write(bytes,0,n);}buffer.Position=0;
   using var reader=XmlReader.Create(buffer,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536});var xml=XDocument.Load(reader);var device=xml.Descendants().FirstOrDefault(x=>x.Name.LocalName=="device");if(device==null)return ("","");string Field(string key)=>string.Concat((device.Elements().FirstOrDefault(x=>x.Name.LocalName==key)?.Value??"").Where(c=>!char.IsControl(c)).Take(160)).Trim();string model=Field("modelName"),manufacturer=Field("manufacturer"),friendly=Field("friendlyName"),type=Field("deviceType");if(model=="")model=friendly;return (string.Join(" ",new[]{manufacturer,model}.Where(x=>x!="").Distinct(StringComparer.OrdinalIgnoreCase)),type);
  }catch{return ("","");}
 }
}

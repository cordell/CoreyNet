using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Buffers.Binary;
namespace CoreyNet;
public record Adapter(string Id,string Name,string IP,string Mask,bool IsEthernet=false) { public override string ToString()=> $"{Name} — {IP} / {Mask}"; }
public class Device : System.ComponentModel.INotifyPropertyChanged {
 public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
 void Set(ref string field,string value,[System.Runtime.CompilerServices.CallerMemberName] string? name=null){if(field==value)return;field=value;PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs(name));}
 string _IP=""; public string IP {get=>_IP;set=>Set(ref _IP,value);}
 string _Hostname=""; public string Hostname {get=>_Hostname;set=>Set(ref _Hostname,value);}
 string _Method=""; public string Method {get=>_Method;set=>Set(ref _Method,value);}
 string _MAC=""; public string MAC {get=>_MAC;set=>Set(ref _MAC,value);}
 string _Vendor=""; public string Vendor {get=>_Vendor;set=>Set(ref _Vendor,value);}
 string _Ping=""; public string Ping {get=>_Ping;set=>Set(ref _Ping,value);}
 string _Ports=""; public string Ports {get=>_Ports;set=>Set(ref _Ports,value);}
 string _DiscoveryPorts=""; public string DiscoveryPorts {get=>_DiscoveryPorts;set=>Set(ref _DiscoveryPorts,value);}
 string _ScannedPorts=""; public string ScannedPorts {get=>_ScannedPorts;set=>Set(ref _ScannedPorts,value);}
 public bool PortScanPerformed {get;set;}
 string _IdentityEvidence=""; public string IdentityEvidence {get=>_IdentityEvidence;set=>Set(ref _IdentityEvidence,value);}
 string _Alias=""; public string Alias {get=>_Alias;set=>Set(ref _Alias,value);}
 string _Room=""; public string Room {get=>_Room;set=>Set(ref _Room,value);}
 string _Notes=""; public string Notes {get=>_Notes;set=>Set(ref _Notes,value);}
 string _Status="Online"; public string Status {get=>_Status;set=>Set(ref _Status,value);}
 string _Evidence=""; public string Evidence {get=>_Evidence;set=>Set(ref _Evidence,value);}
 string _ConflictStatus=""; public string ConflictStatus {get=>_ConflictStatus;set=>Set(ref _ConflictStatus,value);}
 string _ConflictEvidence=""; public string ConflictEvidence {get=>_ConflictEvidence;set=>Set(ref _ConflictEvidence,value);}
 string _DeviceType=""; public string DeviceType {get=>_DeviceType;set=>Set(ref _DeviceType,value);}
 string _Model=""; public string Model {get=>_Model;set=>Set(ref _Model,value);}
 string _Manufacturer=""; public string Manufacturer {get=>_Manufacturer;set=>Set(ref _Manufacturer,value);}
 DateTimeOffset? _lastConfirmed; public DateTimeOffset? LastConfirmed {get=>_lastConfirmed;set{if(_lastConfirmed==value)return;_lastConfirmed=value;PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs(nameof(LastSeen)));}}
 public DateTimeOffset? FirstObserved {get;set;}
 string _retentionState=""; public string RetentionState {get=>_retentionState;set=>Set(ref _retentionState,value);}
 public string LastSeen => LastConfirmed?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")??"—";
 string _neighborState=""; public string NeighborState {get=>_neighborState;set=>Set(ref _neighborState,value);}
 string _Advertised=""; public string Advertised {get=>_Advertised;set=>Set(ref _Advertised,value);}
}
public record Profile(string Name,string IP,string Mask,string Gateway,string DNS,bool DHCP) { public override string ToString()=>Name+" — "+(DHCP?"DHCP":IP); }
public static partial class Net {
 [DllImport("iphlpapi.dll", ExactSpelling=true)] static extern int SendARP(uint dest,uint src,byte[] mac,ref uint len);
 public static List<Adapter> Adapters()=>NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).SelectMany(n=>n.GetIPProperties().UnicastAddresses.Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork).Select(a=>new Adapter(n.Id,n.Name,a.Address.ToString(),a.IPv4Mask.ToString()))).ToList();
 public static List<Adapter> ProfileAdapters(){var result=new List<Adapter>();foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){bool ethernet=n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetFx or NetworkInterfaceType.FastEthernetT or NetworkInterfaceType.Ethernet3Megabit;if(!ethernet&&n.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211)continue;try{var props=n.GetIPProperties();if(props.GetIPv4Properties()==null)continue;var ip=props.UnicastAddresses.FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork);result.Add(new Adapter(n.Id,n.Name,ip?.Address.ToString()??"No IPv4",ip?.IPv4Mask.ToString()??"—",ethernet));}catch{}}return result.OrderByDescending(x=>x.IsEthernet).ThenByDescending(x=>x.Name.Equals("Ethernet",StringComparison.OrdinalIgnoreCase)).ThenBy(x=>x.Name).ToList();}
 public static uint Num(string s){var a=IPAddress.Parse(s); if(a.AddressFamily!=AddressFamily.InterNetwork)throw new FormatException("IPv4 required");return BinaryPrimitives.ReadUInt32BigEndian(a.GetAddressBytes());}
 public static string IP(uint n)=>new IPAddress(new byte[]{(byte)(n>>24),(byte)(n>>16),(byte)(n>>8),(byte)n}).ToString();
 public static (string,string) Range(Adapter a){uint ip=Num(a.IP),mask=Num(a.Mask),lo=ip&mask,hi=lo|~mask;return hi-lo<2?(IP(lo),IP(hi)):(IP(lo+1),IP(hi-1));}
 public static string Arp(string ip,string source){try{byte[] b=new byte[6];uint l=6;int r=SendARP(BitConverter.ToUInt32(IPAddress.Parse(ip).GetAddressBytes()),BitConverter.ToUInt32(IPAddress.Parse(source).GetAddressBytes()),b,ref l);return r==0&&l==6&&ValidMac(b)?string.Join(":",b.Select(x=>x.ToString("X2"))):"";}catch{return "";}}
 public static async Task<long?> PingIP(string ip,int timeout=600){try{using var p=new Ping();var r=await p.SendPingAsync(ip,timeout);return r.Status==IPStatus.Success?r.RoundtripTime:null;}catch{return null;}}
 public static async Task<bool> Port(string ip,int port,string source,CancellationToken ct){try{using var c=new TcpClient(new IPEndPoint(IPAddress.Parse(source),0));using var t=CancellationTokenSource.CreateLinkedTokenSource(ct);t.CancelAfter(650);await c.ConnectAsync(IPAddress.Parse(ip),port,t.Token);return true;}catch{return false;}}
 static async Task<string> Reverse(string ip){try{var h=await Dns.GetHostEntryAsync(IPAddress.Parse(ip)).WaitAsync(TimeSpan.FromMilliseconds(1800));return h.HostName==ip?"":h.HostName;}catch{return "";}}
 static async Task<string> Nbns(string ip,string source,CancellationToken ct){try{using var u=new UdpClient(new IPEndPoint(IPAddress.Parse(source),0));u.Connect(ip,137);byte[] q=new byte[50];q[0]=0x47;q[1]=0x21;q[5]=1;q[12]=32;q[13]=0x43;q[14]=0x4b;for(int i=15;i<45;i++)q[i]=0x41;q[47]=0x21;q[49]=1;await u.SendAsync(q,q.Length);using var t=CancellationTokenSource.CreateLinkedTokenSource(ct);t.CancelAfter(1800);var b=(await u.ReceiveAsync(t.Token)).Buffer;return ParseNbns(b,q[0],q[1]);}catch{return "";}}
 public static string ParseNbns(byte[] b,byte id1,byte id2){try{if(b.Length<12||b[0]!=id1||b[1]!=id2||(b[2]&128)==0||(b[3]&15)!=0)return "";int p=12,qn=(b[4]<<8)|b[5],an=(b[6]<<8)|b[7];for(int i=0;i<qn;i++){SkipName(b,ref p);p+=4;}string server="";for(int i=0;i<an;i++){SkipName(b,ref p);if(p+10>b.Length)return "";int type=(b[p]<<8)|b[p+1],len=(b[p+8]<<8)|b[p+9];p+=10;int end=p+len;if(end>b.Length)return "";if(type==33&&len>0){int n=b[p++];if(p+n*18>end)return "";for(int j=0;j<n;j++,p+=18){int suffix=b[p+15];if((b[p+16]&128)!=0)continue;string name=Encoding.ASCII.GetString(b,p,15).Trim();if(name.Length==0||name.Any(c=>!char.IsLetterOrDigit(c)&&c!='-'&&c!='_'&&c!='.'))continue;if(suffix==0)return name;if(suffix==32)server=name;}}p=end;}return server;}catch{return "";}}
 static void SkipName(byte[] b,ref int p){while(p<b.Length){int n=b[p++];if(n==0)return;if((n&192)==192){p++;return;}p+=n;}throw new FormatException();}
 static string ReadName(byte[] b,ref int p,int depth=0){if(depth>12)throw new FormatException();var s=new List<string>();while(p<b.Length){int n=b[p++];if(n==0)return string.Join('.',s);if((n&192)==192){int x=((n&63)<<8)|b[p++];s.Add(ReadName(b,ref x,depth+1));return string.Join('.',s);}if(n>63||p+n>b.Length)throw new FormatException();s.Add(Encoding.UTF8.GetString(b,p,n));p+=n;}throw new FormatException();}
 static async Task<string> Mdns(string ip,string source,CancellationToken ct){try{using var u=new UdpClient(new IPEndPoint(IPAddress.Parse(source),0));u.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastInterface,IPAddress.Parse(source).GetAddressBytes());var labels=ip.Split('.').Reverse().Concat(new[]{"in-addr","arpa"});var q=new List<byte>(new byte[]{0,0,0,0,0,1,0,0,0,0,0,0});foreach(var l in labels){q.Add((byte)l.Length);q.AddRange(Encoding.ASCII.GetBytes(l));}q.AddRange(new byte[]{0,0,12,128,1});await u.SendAsync(q.ToArray(),q.Count,new IPEndPoint(IPAddress.Parse("224.0.0.251"),5353));using var t=CancellationTokenSource.CreateLinkedTokenSource(ct);t.CancelAfter(1500);while(!t.IsCancellationRequested){var r=await u.ReceiveAsync(t.Token);var b=r.Buffer;if(b.Length<12||(b[2]&128)==0)continue;int p=12,qn=(b[4]<<8)|b[5],an=(b[6]<<8)|b[7];for(int i=0;i<qn;i++){SkipName(b,ref p);p+=4;}for(int i=0;i<an;i++){string name=ReadName(b,ref p);int type=(b[p]<<8)|b[p+1];int len=(b[p+8]<<8)|b[p+9];p+=10;int next=p+len;if(type==12&&name.Equals(string.Join('.',labels),StringComparison.OrdinalIgnoreCase))return ReadName(b,ref p);p=next;}}return "";}catch{return "";}}
 public static (uint,uint) Cidr(string input){var parts=input.Trim().Split('/');if(parts.Length!=2||!int.TryParse(parts[1],out int bits)||bits<0||bits>32)throw new FormatException("Invalid CIDR prefix");uint mask=bits==0?0:uint.MaxValue<<(32-bits),lo=Num(parts[0])&mask,hi=lo|~mask;return bits>=31?(lo,hi):(lo+1,hi-1);}
 // Read the IPv4 neighbor table once per phase, scoped to the selected adapter.
 [DllImport("iphlpapi.dll", ExactSpelling=true)] static extern uint GetIpNetTable(IntPtr table,ref uint size,bool order);
 public static Dictionary<string,string> Neighbors(Adapter a){
  var result=new Dictionary<string,string>();IntPtr buf=IntPtr.Zero;
  try{int index=NetworkInterface.GetAllNetworkInterfaces().First(n=>n.Id==a.Id).GetIPProperties().GetIPv4Properties().Index;uint size=0;GetIpNetTable(IntPtr.Zero,ref size,false);
   for(int attempt=0;attempt<3&&size>=4;attempt++){if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);buf=Marshal.AllocHGlobal(checked((int)size));uint capacity=size;uint rc=GetIpNetTable(buf,ref size,false);if(rc==122)continue;if(rc!=0)break;
    int count=Marshal.ReadInt32(buf);for(int i=0;i<count&&4L+(i+1L)*24<=capacity;i++){var row=IntPtr.Add(buf,4+i*24);if(Marshal.ReadInt32(row)!=index||Marshal.ReadInt32(row,4)!=6||Marshal.ReadInt32(row,20)==2)continue;byte[] mac=new byte[6];Marshal.Copy(IntPtr.Add(row,8),mac,0,6);if(mac.All(x=>x==0)||mac.All(x=>x==255)||(mac[0]&1)!=0)continue;var ip=new IPAddress(BitConverter.GetBytes(Marshal.ReadInt32(row,16))).ToString();result[ip]=string.Join(":",mac.Select(x=>x.ToString("X2")));}break;
   }
  }catch{}finally{if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);}return result;
 }
 public static Device ArpObserved(string ip,string mac)=>new(){IP=ip,MAC=mac,Vendor=Vendor(mac),Ping="—",Status="Cached",Evidence="ARP cache (not confirmed)"};
 // Dedicated, bounded native workers avoid starving asynchronous socket continuations.
 public static Task RetryArp(IEnumerable<string> addresses,Adapter a,Action<string,string> report,CancellationToken ct){
  var queue=new System.Collections.Concurrent.ConcurrentQueue<string>(addresses);int workers=Math.Min(48,queue.Count);
  return Task.WhenAll(Enumerable.Range(0,workers).Select(_=>Task.Factory.StartNew(()=>{while(!ct.IsCancellationRequested&&queue.TryDequeue(out var ip)){var mac=Arp(ip,a.IP);if(!ct.IsCancellationRequested)report(ip,mac);}},CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default)));
 }
 public static async Task<Device?> Discover(string ip,Adapter a,CancellationToken ct){
  ct.ThrowIfCancellationRequested();
  if(ip==a.IP){var raw=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.Id==a.Id)?.GetPhysicalAddress().ToString()??"";var mac=raw.Length==12?string.Join(":",Enumerable.Range(0,6).Select(i=>raw.Substring(i*2,2))):raw;return new Device{IP=ip,MAC=mac,Vendor=Vendor(mac),Ping="0 ms",Evidence="Local adapter",Status="Online"};}
  var ping=PingIP(ip,850);var tcp=Task.WhenAll(new[]{80,443}.Select(async p=>(port:p,ok:await Port(ip,p,a.IP,ct))));await Task.WhenAll(ping,tcp);ct.ThrowIfCancellationRequested();var ms=ping.Result;string open=PortEvidence.Format(tcp.Result.Where(x=>x.ok).Select(x=>x.port));bool reachable=open!="";if(!ms.HasValue&&!reachable)return null;
  return new Device{IP=ip,Ping=ms.HasValue?$"{ms} ms":"—",Status="Online",Evidence=ms.HasValue?"ICMP":"TCP",Ports=open,DiscoveryPorts=open};
 }
 public record Verification(long? Ping,string Evidence,string MAC,string NeighborState,bool ArpAttempted,uint ArpError,string DiscoveryPorts="");
 // A refusal is a network response, not an open port. Keep the port scanner unchanged.
 static async Task<string> VerifyTcp(string ip,int port,string source,CancellationToken ct){
  try{using var client=new TcpClient(new IPEndPoint(IPAddress.Parse(source),0));using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(1400);await client.ConnectAsync(IPAddress.Parse(ip),port,timeout.Token);return "TCP response";}
  catch(SocketException e) when(e.SocketErrorCode==SocketError.ConnectionRefused){return "TCP refused (response)";}
  catch{return "";}
 }
 public static async Task<Verification> Verify(string ip,Adapter a,bool freshArp,CancellationToken ct){
  ct.ThrowIfCancellationRequested();
  var ping=PingIP(ip,1600);var tcp=Task.WhenAll(new[]{80,443}.Select(async p=>(port:p,result:await VerifyTcp(ip,p,a.IP,ct))));
  await Task.WhenAll(ping,tcp);ct.ThrowIfCancellationRequested();
  string open=PortEvidence.ConfirmedVerificationPorts(tcp.Result);
  if(ping.Result is long ms)return new(ms,"ICMP retry","","",false,0,open);
  var response=tcp.Result.Select(x=>x.result).FirstOrDefault(x=>x=="TCP response")??tcp.Result.Select(x=>x.result).FirstOrDefault(x=>x!="");
  if(response!=null)return new(null,response,"","",false,0,open);
  if(!freshArp)return new(null,"","","",false,0);
  var arp=await Task.Run(()=>FreshArp(ip,a),ct);ct.ThrowIfCancellationRequested();
  return new(null,"",arp.MAC,arp.State,true,arp.Error);
 }
 public static async Task<Device> Identify(Device d,Adapter a,bool deep,bool ports,CancellationToken ct,int[]? selectedPorts=null){
  var dns=Reverse(d.IP);var nb=deep?Nbns(d.IP,a.IP,ct):Task.FromResult("");var md=deep?Mdns(d.IP,a.IP,ct):Task.FromResult("");
  var checks=selectedPorts??PortFingerprints.LegacyPorts();
  var open=Task.WhenAll((ports?checks:Array.Empty<int>()).Select(async p=>(p,ok:await Port(d.IP,p,a.IP,ct))));
  await Task.WhenAll(dns,nb,md,open);ct.ThrowIfCancellationRequested();
  d.Hostname=dns.Result!=""?dns.Result:nb.Result!=""?nb.Result:md.Result;
  d.Method=dns.Result!=""?"DNS":nb.Result!=""?"NetBIOS":md.Result!=""?"mDNS":"";
  PortEvidence.RecordScan(d,ports,open.Result.Where(p=>p.ok).Select(p=>p.p));
  if(d.Ports!=""&&d.Status!="Online"){d.Status="Online";d.Evidence="TCP";}if(nb.Result!=""&&d.Status!="Online"){d.Status="Online";d.Evidence="NetBIOS response";}return d;
 }
 // One subnet-wide SSDP request, not one broadcast per IP. Use only names actually
 // advertised by the responding address; never fetch arbitrary LOCATION URLs.
 public static async Task<Dictionary<string,AdvertisementSet>> Ssdp(Adapter a,CancellationToken ct){
  var names=new Dictionary<string,AdvertisementSet>();try{using var u=new UdpClient(new IPEndPoint(IPAddress.Parse(a.IP),0));u.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastInterface,IPAddress.Parse(a.IP).GetAddressBytes());
  var q=Encoding.ASCII.GetBytes("M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: ssdp:all\r\n\r\n");
  await u.SendAsync(q,q.Length,new IPEndPoint(IPAddress.Parse("239.255.255.250"),1900));using var t=CancellationTokenSource.CreateLinkedTokenSource(ct);t.CancelAfter(3500);
  while(!t.IsCancellationRequested){var r=await u.ReceiveAsync(t.Token);string ip=r.RemoteEndPoint.Address.ToString();if((Num(ip)&Num(a.Mask))!=(Num(a.IP)&Num(a.Mask)))continue;var ad=DeviceIdentity.ParseAdvertisement(Encoding.ASCII.GetString(r.Buffer));if(ad==null)continue;if(!names.TryGetValue(ip,out var set)){set=new AdvertisementSet();names[ip]=set;}set.Add(ad);}
  }catch{}return names;
 }
 static readonly Lazy<Dictionary<string,string>> vendors=new(LoadVendors);
 public static int VendorCount=>vendors.Value.Count;
 static Dictionary<string,string> LoadVendors(){
  var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  void ReadFile(string path){try{if(File.Exists(path))foreach(var line in File.ReadLines(path))AddVendor(d,line);}catch{}}
  try{using var stream=typeof(Net).Assembly.GetManifestResourceStream("CoreyNet.oui.csv");if(stream!=null){using var reader=new StreamReader(stream);string? line;while((line=reader.ReadLine())!=null)AddVendor(d,line);}}catch{}
  ReadFile(Path.Combine(AppContext.BaseDirectory,"oui.csv"));
  // Local registry takes precedence over embedded/portable copies.
  ReadFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CoreyNet","oui.csv"));
  return d;
 }
 static void AddVendor(Dictionary<string,string> d,string line){
  int comma=line.IndexOf(',');if(comma<0)return;
  string key=line[..comma].TrimStart('\uFEFF').Replace(":","").Replace("-","").Trim();
  string name=line[(comma+1)..].Trim().Trim('"');
  if((key.Length is 6 or 7 or 9)&&key.All(Uri.IsHexDigit)&&name!="")d[key]=name;
 }
 public static string Vendor(string mac){
  try{if(!ValidMac(mac))return "";string key=mac.Replace(":","").Replace("-","");
   if((Convert.ToByte(key[..2],16)&2)!=0)return "Locally administered";
   var db=vendors.Value;
   foreach(int length in new[]{9,7,6})if(db.TryGetValue(key[..length],out var name))return name;
   return "Unknown";
  }catch{return "";}
 }
 public static string AdapterLinkLabel(Adapter a){
  try{
   var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.Id==a.Id);
   if(nic==null||nic.OperationalStatus!=OperationalStatus.Up)return a.Name+" · Disconnected";
   long speed=nic.Speed;if(speed<=0||speed==long.MaxValue)return a.Name+" · Link speed unavailable";
   string rate=speed>=1000000000?FormattableString.Invariant($"{speed/1000000000d:0.##} Gbps"):speed>=1000000?FormattableString.Invariant($"{speed/1000000d:0.##} Mbps"):FormattableString.Invariant($"{speed/1000d:0.##} kbps");
   return a.Name+" · "+rate+" link";
  }catch{return a.Name+" · Link speed unavailable";}
 }
}

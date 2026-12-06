using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
namespace CoreyNet;
public record NeighborObservation(string MAC,string State);
public static partial class Net {
 // Windows x64 MIB_IPNET_ROW2: SOCKADDR_INET (28), index (4), LUID (8),
 // physical address (32), length (4), state (4), flags (1), padding, reachability (4).
 [StructLayout(LayoutKind.Explicit,Size=88)] struct NativeNeighbor {
  [FieldOffset(0)] public ushort Family;
  [FieldOffset(4)] public uint IPv4;
  [FieldOffset(28)] public uint InterfaceIndex;
  [FieldOffset(72)] public uint AddressLength;
  [FieldOffset(76)] public int State;
 }
 [DllImport("iphlpapi.dll",ExactSpelling=true)] static extern uint GetIpNetTable2(ushort family,out IntPtr table);
 [DllImport("iphlpapi.dll",ExactSpelling=true)] static extern void FreeMibTable(IntPtr table);
 internal static bool ValidMac(byte[] mac)=>mac.Length==6&&mac.Any(x=>x!=0)&&mac.Any(x=>x!=255)&&(mac[0]&1)==0;
 internal static bool ValidMac(string mac){try{return ValidMac(Convert.FromHexString(mac.Replace(":","").Replace("-","")));}catch{return false;}}
 public static Dictionary<string,NeighborObservation> NeighborStates(Adapter a){
  var result=new Dictionary<string,NeighborObservation>();IntPtr table=IntPtr.Zero;
  try{
   var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.Id==a.Id);
   int? index=nic?.GetIPProperties().GetIPv4Properties()?.Index;if(index==null)return result;
   if(GetIpNetTable2(2,out table)!=0||table==IntPtr.Zero)throw new InvalidOperationException("Neighbor state API unavailable");
   int count=Marshal.ReadInt32(table);if(count<0||count>1000000)throw new InvalidOperationException("Unexpected neighbor count");
   for(int i=0;i<count;i++){
    var ptr=IntPtr.Add(table,checked(8+i*Marshal.SizeOf<NativeNeighbor>()));var row=Marshal.PtrToStructure<NativeNeighbor>(ptr);
    if(row.Family!=2||row.InterfaceIndex!=(uint)index.Value)continue;
    string ip=new IPAddress(BitConverter.GetBytes(row.IPv4)).ToString();
    string state=row.State switch{0=>"Unreachable",1=>"Incomplete",2=>"Probe",3=>"Delay",4=>"Stale",5=>"Reachable",6=>"Permanent",_=>"Unknown"};
    string mac="";if(row.AddressLength==6){byte[] b=new byte[6];Marshal.Copy(IntPtr.Add(ptr,40),b,0,6);if(ValidMac(b))mac=string.Join(":",b.Select(x=>x.ToString("X2")));}
    result[ip]=new(mac,state);
   }
  }catch{foreach(var kv in Neighbors(a))result[kv.Key]=new(kv.Value,"Unknown");}
  finally{if(table!=IntPtr.Zero)FreeMibTable(table);}return result;
 }
 public static string? NetworkKey(Adapter a){try{
  var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.Id==a.Id);if(nic==null||nic.OperationalStatus!=OperationalStatus.Up)return null;
  var props=nic.GetIPProperties();if(!props.UnicastAddresses.Any(x=>x.Address.ToString()==a.IP&&x.Address.AddressFamily==AddressFamily.InterNetwork&&x.IPv4Mask.ToString()==a.Mask))return null;
  var gw=props.GatewayAddresses.Where(g=>g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any)).Select(g=>g.Address.ToString()).OrderBy(x=>x).ToArray();
  var neighbors=NeighborStates(a);return string.Join("|",a.Id,a.IP,a.Mask,string.Join(",",gw.Select(ip=>ip+":"+(neighbors.TryGetValue(ip,out var n)&&ValidMac(n.MAC)?n.MAC:"?"))));
 }catch{return null;}}
}

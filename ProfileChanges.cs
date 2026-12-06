using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Principal;
using System.Windows;
namespace CoreyNet;
public static class ProfileChanges {
 public static bool IsAdmin(){using var identity=WindowsIdentity.GetCurrent();return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);}
 public static void Validate(Profile p){if(p.DHCP)return;Net.Num(p.IP);uint m=Net.Num(p.Mask),inv=~m;if(m==0||(inv&(inv+1))!=0)throw new FormatException("Invalid subnet mask.");if(p.Gateway!="")Net.Num(p.Gateway);if(p.DNS!="")Net.Num(p.DNS);}
 static NetworkInterface Find(string id)=>NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.Id==id&&Net.ProfileAdapters().Any(a=>a.Id==id))??throw new InvalidOperationException("Selected adapter is unavailable.");
 public static bool IsConnected(string id)=>Find(id).OperationalStatus==OperationalStatus.Up;
 public static string Current(string id){var n=Find(id);var p=n.GetIPProperties();var ipv4=p.GetIPv4Properties();var addresses=p.UnicastAddresses.Where(x=>x.Address.AddressFamily==AddressFamily.InterNetwork).Select(x=>$"{x.Address} / {x.IPv4Mask}");var ip=string.Join(", ",addresses);var gw=string.Join(", ",p.GatewayAddresses.Where(x=>x.Address.AddressFamily==AddressFamily.InterNetwork).Select(x=>x.Address));var dns=string.Join(", ",p.DnsAddresses.Where(x=>x.AddressFamily==AddressFamily.InterNetwork));return $"{n.Name} | Link: {n.OperationalStatus} | DHCP: {(ipv4.IsDhcpEnabled?"Enabled":"Disabled")}\nIPv4: {(ip==""?"None":ip)} | Gateway: {(gw==""?"None":gw)} | DNS: {(dns==""?"None":dns)}";}
 public static async Task<string> ApplyAsync(string id,Profile p){Validate(p);if(IsAdmin())return await Task.Run(()=>Execute(id,p));var psi=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true,Verb="runas"};foreach(var arg in new[]{"--apply-profile",id,p.DHCP?"dhcp":"static",p.DHCP?"-":p.IP,p.DHCP?"-":p.Mask,p.DHCP||p.Gateway==""?"-":p.Gateway,p.DHCP||p.DNS==""?"-":p.DNS})psi.ArgumentList.Add(arg);using var proc=Process.Start(psi)??throw new InvalidOperationException("Could not start elevated helper.");await proc.WaitForExitAsync();if(proc.ExitCode!=0)throw new InvalidOperationException("Profile failed or could not be verified. See the elevated helper's error message.");return await Task.Run(()=>Verify(id,p,0));}
 public static int RunHelper(string[] args){try{if(!IsAdmin()||args.Length!=7||args[2] is not ("dhcp" or "static"))throw new InvalidOperationException("Invalid elevated profile request.");string Empty(string s)=>s=="-"?"":s;Execute(args[1],new Profile("",Empty(args[3]),Empty(args[4]),Empty(args[5]),Empty(args[6]),args[2]=="dhcp"));return 0;}catch(Exception e){MessageBox.Show(e.Message,"CoreyNet — profile error");return 3;}}
 static string Run(string exe,params string[] args){var psi=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};foreach(var a in args)psi.ArgumentList.Add(a);using var proc=Process.Start(psi)??throw new InvalidOperationException("Could not start "+exe);var stdout=proc.StandardOutput.ReadToEndAsync();var stderr=proc.StandardError.ReadToEndAsync();if(!proc.WaitForExit(12000)){try{proc.Kill(true);}catch{}throw new TimeoutException("Windows network command timed out; configuration may be partial. Refresh and verify.");}var output=stdout.GetAwaiter().GetResult().Trim();var error=stderr.GetAwaiter().GetResult().Trim();if(proc.ExitCode!=0)throw new InvalidOperationException($"Windows network command failed ({proc.ExitCode}): {output} {error}".Trim());return output;}
 static string Canon(string s)=>Net.IP(Net.Num(s));
 static string Execute(string id,Profile p){
  Validate(p);
  if(!IsAdmin())throw new InvalidOperationException("Administrator privileges required.");
  var adapter=Find(id);
  if(adapter.OperationalStatus!=OperationalStatus.Up)throw new InvalidOperationException("The target adapter is disconnected. No profile commands were run. Reconnect or open Windows network settings.");
  int index=adapter.GetIPProperties().GetIPv4Properties().Index;
  string name="name="+index;
  string netsh=System.IO.Path.Combine(Environment.SystemDirectory,"netsh.exe");
  if(p.DHCP){
   Run(netsh,"interface","ipv4","set","address",name,"source=dhcp");
   Run(netsh,"interface","ipv4","set","dnsservers",name,"source=dhcp");
  }else{
   Run(netsh,"interface","ipv4","set","address",name,"source=static","address="+Canon(p.IP),"mask="+Canon(p.Mask),"gateway="+(p.Gateway==""?"none":Canon(p.Gateway)));
   if(p.DNS!="")Run(netsh,"interface","ipv4","set","dnsservers",name,"source=static","address="+Canon(p.DNS),"validate=no");
  }
  return Verify(id,p,5000);
 }
 // DHCP mode is an ActiveStore property, persistent across reboot. Do not
 // require a DHCP field from PersistentStore. Read fresh Windows adapter data
 // and verify the active addresses; avoid invoking PowerShell or removing IPs
 // by hand. No lease is not the same as a failed DHCP configuration.
 static string Verify(string id,Profile p,int waitMs){
  var timer=Stopwatch.StartNew();
  string last="Windows has not yet reported the requested IPv4 configuration.";
  do{
   var adapter=Find(id);
   var props=adapter.GetIPProperties();
   bool dhcp=props.GetIPv4Properties().IsDhcpEnabled;
   var ips=props.UnicastAddresses.Where(x=>x.Address.AddressFamily==AddressFamily.InterNetwork).ToArray();
   var manual=ips.Where(x=>x.PrefixOrigin==PrefixOrigin.Manual).ToArray();
   bool connected=adapter.OperationalStatus==OperationalStatus.Up;
   if(p.DHCP){
    if(!dhcp)last="DHCP is not enabled in the active Windows configuration.";
    else if(manual.Length>0)last="DHCP is enabled, but manual IPv4 addresses remain: "+string.Join(", ",manual.Select(x=>x.Address.ToString()))+". Check Windows network settings.";
    else if(!connected)return "DHCP mode enabled; link went down. No active manual IPv4 reported; verify lease after reconnecting.";
    else if(ips.Any(x=>x.PrefixOrigin==PrefixOrigin.Dhcp && x.DuplicateAddressDetectionState==DuplicateAddressDetectionState.Preferred && !x.Address.ToString().StartsWith("169.254.",StringComparison.Ordinal)))return "Verified active DHCP configuration; lease acquired.";
    else last="DHCP mode enabled; no active manual IPv4 remains. Waiting for a DHCP lease.";
   }else{
    if(dhcp)last="Windows still reports DHCP enabled.";
    else if(manual.Any(x=>x.Address.ToString()==Canon(p.IP)&&x.IPv4Mask.ToString()==Canon(p.Mask)&&x.DuplicateAddressDetectionState==DuplicateAddressDetectionState.Preferred))return "Verified active static IPv4 configuration: "+Canon(p.IP)+" / "+Canon(p.Mask)+(connected?".":". Link went down; recheck after reconnecting.");
    else last="Requested static IPv4 address and mask are not yet reported as preferred by Windows.";
   }
   if(timer.ElapsedMilliseconds>=waitMs)break;
   System.Threading.Thread.Sleep((int)Math.Min(350,Math.Max(1,waitMs-timer.ElapsedMilliseconds)));
  }while(true);
  if(p.DHCP&&last.StartsWith("DHCP mode enabled; no active manual",StringComparison.Ordinal))return last;
  throw new InvalidOperationException("Profile commands finished, but verification was incomplete. "+last+" Refresh adapter status before retrying.");
 }
}

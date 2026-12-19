using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
namespace CoreyNet;

// Pure target and echo-result helpers are shared by the Tools UI and offline fixtures.
public sealed record ToolTargetChoice(string IP,string Hostname,string Status,string Model="",string Vendor="") {
    static string Meaningful(string? value) {
        var text=value?.Trim()??"";
        return text.ToLowerInvariant() is "" or "unknown" or "locally administered" or "n/a" or "—" or "-"
            ? "" : text;
    }
    // Display-only identity; preserve existing model qualifiers and identify
    // MAC vendors as such. Never concatenate a label into the actual IP.
    public int IdentityRank => Meaningful(Hostname)!=""?3:Meaningful(Model)!=""?2:Meaningful(Vendor)!=""?1:0;
    public string Label {
        get {
            var name=Meaningful(Hostname);
            if(name=="")name=Meaningful(Model);
            if(name=="") {
                var vendor=Meaningful(Vendor);
                if(vendor!="")name=vendor+" (MAC vendor)";
            }
            return IP+(name==""?"":"  —  "+name)+(Status=="Online"?"":"  ["+Status+"]");
        }
    }
}
public static class ToolDiagnostics {
    // Use unambiguous dotted-decimal IPv4. Never silently choose another target.
    public static bool TryTarget(string text,out IPAddress address) {
        address=IPAddress.None;
        var parts=text.Trim().Split('.');
        if(parts.Length!=4 || parts.Any(x=>x.Length==0 || x.Length>3 ||
            (x.Length>1 && x[0]=='0') || x.Any(c=>c<'0'||c>'9') ||
            !byte.TryParse(x,NumberStyles.None,CultureInfo.InvariantCulture,out _))) return false;
        if(!IPAddress.TryParse(text.Trim(),out var ip)||ip.AddressFamily!=AddressFamily.InterNetwork)return false;
        address=ip;return true;
    }
    public static bool TryEndpoint(string target,string portText,out IPAddress address,out int port) {
        port=0;
        return TryTarget(target,out address)&&int.TryParse(portText.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out port)&&port>=1&&port<=65535;
    }
    // Caller supplies only current observations. Bind labels independently from
    // the target text, and keep one entry per actual IP in numeric order.
    public static ToolTargetChoice[] TargetChoices(IEnumerable<ToolTargetChoice> observations) =>
        observations.Where(x=>TryTarget(x.IP,out _) && x.Status!="Saved / unverified" && x.Status!="Previously seen")
            .GroupBy(x=>x.IP,StringComparer.Ordinal)
            .Select(g=>g.OrderByDescending(x=>x.Status=="Online").ThenByDescending(x=>x.IdentityRank).First())
            .OrderBy(x=>IPv4Order(x.IP)).ToArray();
    static uint IPv4Order(string address) {
        var b=IPAddress.Parse(address).GetAddressBytes();
        return ((uint)b[0]<<24)|((uint)b[1]<<16)|((uint)b[2]<<8)|b[3];
    }
    public sealed record Echo(IPStatus? Status,IPAddress? Source,long? Ms,string Error="") {
        public bool ValidFor(IPAddress target) => Status==IPStatus.Success&&Source?.Equals(target)==true&&Ms.HasValue&&Error=="";
        public string Describe(IPAddress target) {
            if(Error!="")return "Probe error: "+Error;
            if(ValidFor(target))return $"Echo reply from {Source}: {Ms} ms";
            if(Status==IPStatus.Success)return "Echo reply not accepted: unexpected source or missing latency";
            return Status switch {
                IPStatus.TimedOut=>"Request timed out",
                IPStatus.DestinationHostUnreachable=>"Destination host unreachable",
                IPStatus.DestinationNetworkUnreachable=>"Destination network unreachable",
                IPStatus.DestinationPortUnreachable=>"Destination port unreachable",
                _=>Status?.ToString()??"Unknown probe result"
            };
        }
    }
    public static string FormatEchoes(IPAddress target,IReadOnlyList<Echo> attempts) {
        var good=attempts.Where(x=>x.ValidFor(target)).ToArray();
        int n=attempts.Count, failed=n-good.Length, errors=attempts.Count(x=>x.Error!="");
        string pct=n==0?"n/a":(100d*failed/n).ToString("0.#",CultureInfo.InvariantCulture)+"%";
        var lines=new List<string> {
            $"Ping {target} — "+(good.Length>0?"ICMP reachable":"No successful ICMP echo replies (reachability unconfirmed)"),
            $"Attempts: {n}  |  Valid echo replies: {good.Length}  |  Without valid echo: {failed} ({pct})"
        };
        if(errors>0)lines.Add($"Probe errors: {errors} (included above; not proof of network packet loss)");
        if(good.Length>0)lines.Add($"Latency: min {good.Min(x=>x.Ms)} ms / avg {good.Average(x=>x.Ms):0.#} ms / max {good.Max(x=>x.Ms)} ms");
        lines.Add("");lines.AddRange(attempts.Select((x,i)=>$"{i+1}. {x.Describe(target)}"));
        return string.Join(Environment.NewLine,lines);
    }
    public static async Task<string> PingAsync(IPAddress target,int count=4) {
        using var ping=new Ping();var attempts=new List<Echo>();var buffer=new byte[32];
        for(int i=0;i<count;i++) {
            try {
                var reply=await ping.SendPingAsync(target,4000,buffer);
                attempts.Add(new(reply.Status,reply.Address,reply.Status==IPStatus.Success?reply.RoundtripTime:null));
            }catch(PingException e) {
                attempts.Add(new(null,null,null,e.InnerException?.Message??e.Message));
            }
            if(i+1<count)await Task.Delay(1000);
        }
        return FormatEchoes(target,attempts);
    }
}

using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace CoreyNet;

public record Advertisement(string Server, string Location, string SearchTarget, string Usn);

// Bounded evidence per peer. Repeated service responses do not overwrite earlier ones.
public sealed class AdvertisementSet {
    readonly HashSet<Advertisement> seen = new();
    public IReadOnlyCollection<Advertisement> Items => seen;
    public void Add(Advertisement ad) {
        if (seen.Count < 32) seen.Add(ad);
    }
    public void Merge(AdvertisementSet other) {
        foreach (var ad in other.Items) Add(ad);
    }
    public string Summary => string.Join(" | ", seen
        .SelectMany(a => new[] { a.Server == "" ? "" : "SSDP server: " + a.Server,
            a.SearchTarget == "" ? "" : "SSDP ST: " + a.SearchTarget })
        .Where(s => s != "").Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s, StringComparer.Ordinal));
    public Uri? DescriptionUri(string ip, Adapter adapter) => seen
        .Where(a => DeviceIdentity.SafeDescriptionUri(a.Location, ip, adapter) != null)
        .OrderByDescending(a => a.SearchTarget.Equals("upnp:rootdevice", StringComparison.OrdinalIgnoreCase))
        .ThenBy(a => a.Location, StringComparer.Ordinal)
        .Select(a => DeviceIdentity.SafeDescriptionUri(a.Location, ip, adapter)).FirstOrDefault();
}

public record DeviceDescription(string Manufacturer, string Model, string FriendlyName, string Evidence);

public static class DeviceIdentity {
    internal static bool Match(string value, string pattern) {
        try { return Regex.IsMatch(value, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50)); }
        catch (RegexMatchTimeoutException) { return false; }
    }
    public static string Clean(string? value, int max = 240) => string.Concat((value ?? "")
        .Where(c => !char.IsControl(c)).Take(max)).Trim();

    public static void Classify(Device d) {
        // Scores are evidence priorities, NOT statistical confidence percentages.
        // Repeated packets cannot inflate a score; MAC assignee alone never proves a product.
        var candidates = new Dictionary<string, (int Score, bool Advertised)>(StringComparer.Ordinal);
        var evidence = new List<string>();
        var modelTokens = new List<(string Type, int Score, string Token)>();
        void Offer(string type, int score, bool advertised = false, string reason = "") {
            string line = $"{type} [{score}]" + (reason=="" ? " — identity/role heuristic" : " — "+reason);
            if(!evidence.Contains(line)) evidence.Add(line);
            if (candidates.TryGetValue(type, out var old))
                candidates[type] = (Math.Max(score, old.Score), advertised || old.Advertised);
            else candidates[type] = (score, advertised);
        }
        // Reclassification must not consume its own inferred or historical model.
        if (d.Model.EndsWith(" (inferred)", StringComparison.Ordinal)) d.Model="";
        string facts = d.Advertised;
        string identity = ((d.Model.EndsWith(" (last known)", StringComparison.Ordinal) ? "" : d.Model) + " " + facts).Replace('_', ' ');
        string hostname = d.Method == "Cached" ? "" : d.Hostname.Replace('_', ' ');
        string vendor = d.Vendor;
        string context = vendor + " " + d.Manufacturer + " " + identity + " " + hostname;
        foreach (var rule in ModelFingerprints.Rules) {
            if(rule.Context!="" && !Match(context,rule.Context)) continue;
            var foundTokens=rule.Tokens(identity);
            int score=90;
            string source="advertised/model";
            if(foundTokens.Length==0) {foundTokens=rule.Tokens(hostname);score=75;source="live hostname";}
            if(foundTokens.Length==0) continue;
            // Generic Tesira name is only a family clue; don't compete with a
            // specific SERVER-IO, FORTE or EX-IO identity.
            if(rule.Type=="Tesira audio device") score=50;
            foreach(string token in foundTokens) {
                Offer(rule.Type,score,false,source+" token: "+Clean(token));
                if(rule.InferModel) modelTokens.Add((rule.Type,score,Clean(token)));
            }
        }
        foreach(var hit in PortFingerprints.Find(vendor,d.Ports))
            Offer(hit.Rule.Type,hit.Rule.Priority,false,"MAC vendor "+Clean(vendor)+" + TCP "+PortEvidence.Format(hit.Ports)+" (consistent with "+hit.Rule.Service+"; protocol unverified)");
        // Display names are product clues, not authenticated physical identity.
        // Prefer a recognizable display name over a generic MediaRenderer role.
        if (Match(identity, DisplayNamePattern)) Offer("TV", 95,false,"display brand + product token in advertised/model text");
        else if (Match(hostname, DisplayNamePattern)) Offer("TV", 75,false,"display brand + product token in live hostname");
        // A MediaRenderer is a role, not proof of a television.
        if (Match(facts, @":device:MediaRenderer:\d+")) Offer("Media renderer", 65, true,"UPnP MediaRenderer device role");
        if (Match(facts, @":device:MediaServer:\d+")) Offer("Media server", 65, true,"UPnP MediaServer device role");
        if (Match(facts, @":device:InternetGatewayDevice:\d+")) Offer("Router", 85, true,"UPnP InternetGatewayDevice role");
        if (Match(facts, @":device:(?:DigitalSecurityCamera|NetworkCamera):\d+")) Offer("Camera", 85, true,"UPnP camera device role");
        if (Match(facts, @":service:(?:AVTransport|RenderingControl):\d+|\bDLNA[- ]renderer\b")) Offer("Media renderer", 55,false,"AVTransport/RenderingControl or DLNA renderer clue");
        if (Match(identity + " " + hostname, @"\bandroid(?:[ .-]|$)")) Offer("Android device", 45,false,"Android identity token");
        if (Match(identity + " " + hostname, @"\b(?:windows|workstation)\b")) Offer("Computer", 45,false,"Windows/workstation identity token");
        // Restore the 0.8.5 combined vendor + hostname fallback. No exact model claim.
        if (Match(vendor, @"\bnvidia\b") && Match(identity + " " + hostname, @"\bandroid\b")) Offer("Media player", 75,false,"NVIDIA MAC vendor + Android identity token");
        if (Match(vendor, @"\bnest labs\b")) Offer("Smart home", 35,false,"Nest Labs MAC vendor");
        if (Match(vendor, @"\bespressif\b")) Offer("IoT", 35,false,"Espressif MAC vendor");
        if (Match(vendor, @"\bai-link\b")) Offer("Networked device", 25,false,"AI-Link MAC vendor");
        var ranked = candidates.OrderByDescending(x => x.Value.Score).ThenBy(x => x.Key, StringComparer.Ordinal).ToArray();
        d.DeviceType = ranked.Length == 0 || (ranked.Length > 1 && ranked[0].Value.Score - ranked[1].Value.Score < 10)
            ? "" : ranked[0].Key + (ranked[0].Value.Advertised ? "" : " (inferred)");
        d.IdentityEvidence=string.Join(" | ",evidence);
        if(ranked.Length>1 && ranked[0].Value.Score-ranked[1].Value.Score<10)
            d.IdentityEvidence+=(evidence.Count==0?"":" | ")+"Conflicting leading candidates; type withheld";
        // Only a unique best token for the winning type can populate an empty model.
        if(d.Model=="" && d.DeviceType!="" && ranked.Length>0) {
            var tokens=modelTokens.Where(x=>x.Type==ranked[0].Key).ToArray();
            if(tokens.Length>0) {
                int best=tokens.Max(x=>x.Score);
                var distinct=tokens.Where(x=>x.Score==best).Select(x=>x.Token).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                // Prefer a complete token (Tesira SERVER-IO vs SERVER-IO).
                var complete=distinct.Where(x=>!distinct.Any(y=>y.Length>x.Length && y.Contains(x,StringComparison.OrdinalIgnoreCase))).ToArray();
                if(complete.Length==1) d.Model=complete[0]+" (inferred)";
            }
        }
    }

    public static Advertisement? ParseAdvertisement(string packet) {
        var lines = packet.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        if (lines.Length == 0 || !Match(lines[0], @"^HTTP/1\.[01] 200(?:\s|$)")) return null;
        string Header(string key) {
            var line = lines.Skip(1).TakeWhile(l => l != "").FirstOrDefault(l => l.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase));
            return line == null ? "" : Clean(line[(key.Length + 1)..], key == "LOCATION" ? 2048 : 240);
        }
        var ad = new Advertisement(Header("SERVER"), Header("LOCATION"), Header("ST"), Header("USN"));
        return ad.Server == "" && ad.Location == "" && ad.SearchTarget == "" ? null : ad;
    }

    public static Uri? SafeDescriptionUri(string location, string ip, Adapter a) {
        try {
            if (!Uri.TryCreate(location, UriKind.Absolute, out var uri) || uri.Scheme != "http" || uri.UserInfo != "" ||
                !IPAddress.TryParse(uri.Host, out var host) || host.AddressFamily != AddressFamily.InterNetwork ||
                !host.Equals(IPAddress.Parse(ip)) || (Net.Num(ip) & Net.Num(a.Mask)) != (Net.Num(a.IP) & Net.Num(a.Mask))) return null;
            uint address = Net.Num(ip), mask = Net.Num(a.Mask);
            if (IPAddress.IsLoopback(host) || address == 0 || address == uint.MaxValue || (address >> 28) >= 14 ||
                (~mask > 1 && (address & ~mask) == ~mask)) return null;
            return uri;
        } catch { return null; }
    }

    public static DeviceDescription ReadDescription(System.IO.Stream stream) {
        using var reader = XmlReader.Create(stream, new XmlReaderSettings {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 65536
        });
        var xml = XDocument.Load(reader);
        var root = xml.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "device");
        if (root == null) return new("", "", "", "");
        string Field(XElement element, string key) => Clean(element.Elements().FirstOrDefault(e => e.Name.LocalName == key)?.Value);
        var facts = new List<string>();
        void Fact(string key, string value) { if (value != "") facts.Add(key + ": " + value); }
        foreach (var element in root.DescendantsAndSelf().Where(e => e.Name.LocalName == "device").Take(16)) {
            string label = element == root ? "UPnP" : "Embedded UPnP";
            Fact(label + " manufacturer", Field(element, "manufacturer"));
            Fact(label + " model", Field(element, "modelName"));
            Fact(label + " friendly name", Field(element, "friendlyName"));
            Fact(label + " type", Field(element, "deviceType"));
            var services = element.Elements().Where(e => e.Name.LocalName == "serviceList")
                .SelectMany(e => e.Elements().Where(s => s.Name.LocalName == "service")).Take(16);
            foreach (var service in services) Fact(label + " service", Field(service, "serviceType"));
        }
        return new(Field(root, "manufacturer"), Field(root, "modelName"), Field(root, "friendlyName"),
            string.Join(" | ", facts.Distinct(StringComparer.OrdinalIgnoreCase)));
    }

    const string DisplayNamePattern = @"\b(?:sharp|sony|samsung|lg|panasonic|philips|hisense|tcl|vizio|nec|viewsonic|newline)\s*[- ]?\s*(?:lcd|oled|qled|tv|display|aquos|bravia)\b";
    static string DisplayBrand(string friendly) {
        string name = friendly.Replace('_', ' ');
        foreach (var brand in new[] { "Sharp", "Sony", "Samsung", "LG", "Panasonic", "Philips", "Hisense", "TCL", "Vizio", "NEC", "ViewSonic", "Newline" })
            if (Match(name, @"\b" + Regex.Escape(brand) + @"\s*[- ]?\s*(?:lcd|oled|qled|tv|display|aquos|bravia)\b")) return brand;
        return "";
    }
    static bool GenericRendererModel(string model) => model == "" || Match(model,
        @"^(?:intel\s+)?(?:dlna\s+)?(?:dmr|media\s*renderer|generic\s+renderer|dlna\s+renderer)$|^intel\s+dlna\b");

    // Copy all available local evidence, even if the peer never answered SSDP.
    // Keep this separate from Advertised so repeated classification cannot feed its own output back.
    public static string CopyEvidence(Device d) {
        var lines = new List<string>();
        void Fact(string label, string value) { if (!string.IsNullOrWhiteSpace(value)) lines.Add(label + ": " + value); }
        Fact("IP", d.IP); Fact("Reachability", d.Status); Fact("Reachability evidence", d.Evidence);
        Fact("MAC", d.MAC); Fact("MAC vendor", d.Vendor);
        if (d.Hostname != "") Fact("Hostname" + (d.Method == "" ? "" : " (" + d.Method + ")"), d.Hostname);
        Fact("Open TCP ports observed", d.Ports);
        Fact("Discovery / verification open TCP ports", d.DiscoveryPorts);
        if(d.PortScanPerformed) Fact("Optional port scan open TCP ports",d.ScannedPorts==""?"None confirmed":d.ScannedPorts);
        else Fact("Optional port scan","Not performed or not recorded");
        Fact("Classification evidence (priority, not probability)",d.IdentityEvidence);
        if((d.Status is "Previously seen" or "Saved / unverified") || d.RetentionState=="History")
            Fact("Observation warning","Identity and port evidence are historical, not a current result");
        Fact("Device manufacturer result", d.Manufacturer); Fact("Model / identity result", d.Model);
        Fact("Device type result", d.DeviceType == "" ? "Unknown" : d.DeviceType);
        Fact("SSDP / UPnP evidence", d.Advertised == "" ? "None collected" : d.Advertised);
        return string.Join(Environment.NewLine, lines);
    }

    public static void ApplyDescription(Device d, DeviceDescription desc) {
        if (desc.Manufacturer != "") d.Manufacturer = desc.Manufacturer;
        if (desc.Model != "") d.Model = desc.Model;
        else if (desc.FriendlyName != "" && d.Model == "") d.Model = desc.FriendlyName + " (friendly name)";
        if (desc.Evidence != "") d.Advertised = string.Join(" | ", new[] { d.Advertised, desc.Evidence }.Where(x => x != ""));
        // A platform's UPnP stack may report its own manufacturer/model. Only override
        // a generic renderer identity when the ROOT friendly name has an explicit display
        // brand + product clue and the manufacturer is empty or a recognized platform.
        string brand = DisplayBrand(desc.FriendlyName);
        bool renderer = Match(desc.Evidence, @":device:MediaRenderer:\d+");
        bool platform = desc.Manufacturer == "" || Match(desc.Manufacturer, @"^\s*(?:intel|realtek)\b");
        bool agrees = brand != "" && Match(desc.Manufacturer, @"\b" + Regex.Escape(brand) + @"\b");
        if (brand != "" && renderer && GenericRendererModel(desc.Model) && (platform || agrees)) {
            if (platform) d.Manufacturer = brand + " (inferred)";
            d.Model = desc.FriendlyName + " (friendly name)";
        }
        Classify(d);
    }

    // Same request budget as 0.8.5: at most one bounded HTTP GET per discovered peer.
    // No DNS resolution, redirects, proxies, credentials, service commands or off-subnet requests.
    public static async Task<DeviceDescription> Describe(string ip, AdvertisementSet ads, Adapter a, CancellationToken ct) {
        try {
            var uri = ads.DescriptionUri(ip, a);
            if (uri == null) return new("", "", "", "");
            var host = IPAddress.Parse(ip);
            using var handler = new SocketsHttpHandler {
                AllowAutoRedirect = false, UseProxy = false, UseCookies = false, Credentials = null,
                ConnectCallback = async (context, token) => {
                    var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    try {
                        socket.Bind(new IPEndPoint(IPAddress.Parse(a.IP), 0));
                        await socket.ConnectAsync(new IPEndPoint(host, uri.Port), token);
                        return new NetworkStream(socket, true);
                    } catch { socket.Dispose(); throw; }
                }
            };
            using var client = new HttpClient(handler);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(1800);
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > 65536) return new("", "", "", "");
            using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var buffer = new System.IO.MemoryStream();
            var bytes = new byte[4096];
            while (true) {
                int n = await input.ReadAsync(bytes.AsMemory(), timeout.Token);
                if (n == 0) break;
                if (buffer.Length + n > 65536) return new("", "", "", "");
                buffer.Write(bytes, 0, n);
            }
            buffer.Position = 0;
            return ReadDescription(buffer);
        } catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch { return new("", "", "", ""); }
    }
}

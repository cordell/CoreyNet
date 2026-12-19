namespace CoreyNet;

// No network I/O. These are vendor-correlated hints, not protocol handshakes.
// Source and limitations for each rule are in AV-FINGERPRINTS.md.
public static class PortFingerprints {
    public sealed record Rule(string VendorPattern, int[] Ports, string Type, string Service, int Priority);
    static readonly Rule[] Rules = {
        new(@"\b(?:qsc|q[- ]?sys)\b", new[]{1702,1710}, "Q-SYS Core-capable device", "Q-SYS ECP/QRC", 65),
        new(@"\bcrestron\b", new[]{41794,41796}, "Crestron control-capable device", "Crestron CIP/secure CIP", 65),
        new(@"\bshure\b", new[]{2202}, "Shure audio device", "Shure third-party control", 65),
        new(@"\bsymetrix\b", new[]{48631}, "Symetrix audio device", "Symetrix control", 65),
        new(@"\bbiamp\b", new[]{12003,61451}, "Tesira audio device", "Tesira discovery/communication", 65),
        new(@"\bextron\b", new[]{4503,4522}, "Extron AV device", "Extron system messaging/file transfer", 60),
        new(@"\blightware\b", new[]{6107}, "Lightware AV device", "Lightware LW3 control", 65)
    };

    // Retain the previous Legacy and Common selections. Expand AV only;
    // never inject these ports into a custom selection or the discovery sweep.
    public static int[] LegacyPorts() => new[]{80,443,22,23,445,554,8080,8443,1702,2202,41794};
    public static int[] AvPorts() => new[]{22,23,80,443,554,5000,7000,8080,8443}
        .Concat(Rules.SelectMany(r=>r.Ports)).Distinct().OrderBy(p=>p).ToArray();

    public static IEnumerable<(Rule Rule, int[] Ports)> Find(string vendor, string ports) {
        var open = PortEvidence.Parse(ports).ToHashSet();
        foreach (var rule in Rules) {
            if (!DeviceIdentity.Match(vendor,rule.VendorPattern)) continue;
            var matched=rule.Ports.Where(open.Contains).ToArray();
            if(matched.Length>0) yield return (rule,matched);
        }
    }
}

// TCP port lists contain only completed connections. A refusal, timeout or
// untested port is not "open". Values are observations, not a continuous status.
public static class PortEvidence {
    public static IEnumerable<int> Parse(string ports) => ports.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
        .Select(s=>int.TryParse(s,out var p)?p:0).Where(p=>p>=1&&p<=65535);
    public static string Format(IEnumerable<int> ports) => string.Join(", ",ports.Where(p=>p>=1&&p<=65535).Distinct().OrderBy(p=>p));
    public static string Merge(params string[] lists) => Format(lists.SelectMany(Parse));
    public static string ConfirmedVerificationPorts(IEnumerable<(int port,string result)> results)
        => Format(results.Where(x=>x.result=="TCP response").Select(x=>x.port));
    public static void RecordDiscovery(Device d,string ports) {
        d.DiscoveryPorts=Merge(d.DiscoveryPorts,ports);
        d.Ports=Merge(d.DiscoveryPorts,d.ScannedPorts);
    }
    public static void RecordScan(Device d,bool performed,IEnumerable<int> open) {
        d.PortScanPerformed=performed;
        d.ScannedPorts=performed?Format(open):"";
        d.Ports=Merge(d.DiscoveryPorts,d.ScannedPorts);
    }
}

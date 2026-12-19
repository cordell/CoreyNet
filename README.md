# CoreyNet

A local-first Windows network toolkit for professional AV commissioning. Built with C# and WPF on .NET 8. Current development baseline: **v0.8.7-dev5**.

## Features

- Local IPv4 subnet scanning with ARP, ICMP, TCP, DNS, NetBIOS, mDNS and SSDP discovery; optional deep lookup, extra ARP sweep and port scanning. Automatic targeted verification retries observed, unconfirmed devices with ICMP and TCP; fresh Windows neighbor resolution is attempted for eligible local IPv4 cache entries.
- Optional **Check duplicate IPs**: three fresh Windows ARP resolutions per eligible discovered device, with distinct MAC evidence, vendor labels, red conflict highlighting and CSV export. Off by default; no packet capture driver, no profile changes.
- Offline MAC vendor lookup (bundled IEEE MA-L, MA-M and MA-S registries; longest-prefix match), device identification, aliases, filtering and CSV export.
- Live results, evidence and reachability states, configurable temporary retention and visibility filters. Online indicates an IP-layer response or the local adapter. ARP reachable indicates fresh link-layer resolution (proxy ARP is possible), not IP-layer connectivity. Cached observations are not proof of live connectivity. The targeted Windows API flushes only the matching neighbor entry; it skips gateways and permanent/unknown neighbor entries. Permission or API failures leave the result unconfirmed.
- Independent Ethernet-first static/DHCP profile manager; optional elevation, confirmation and Windows Settings fallback when disconnected.
- ICMP monitoring with latency, loss, dropout statistics and exportable event logs.
- Local project inventories, comparisons, basic IPv4 planning and network diagnostics.
- Read-only selected adapter link speed in the title bar, refreshed using local Windows interface information (not an internet speed test).
- Blue-gray/light themes, adjustable text, saved column layouts and full-text hover tooltips on nonblank grid cells.

## Local device identification

Deep hostname lookup also retains distinct SSDP service responses (up to 32 per peer across the existing two searches), parses the root device and embedded UPnP device descriptions, and retains manufacturer, model, friendly name and service evidence. Device manufacturer is separate from MAC vendor. Device type heuristics are explicitly labeled inferred; standard advertised roles are reported as roles, not guaranteed physical product types. Conflicting evidence can leave the type unknown. Right-click Copy identity evidence for inspection. At most one same-peer, on-subnet HTTP description GET is made per discovered device, using the existing time and size bounds. No new discovery requests, cloud identification, telemetry or dependencies were introduced. DNS-SD service browsing is deferred. Identity strings are untrusted device-supplied evidence, not authenticated manufacturer claims.

## AV port fingerprints (development candidate)

The optional AV port profile now covers verified TCP service numbers for
Q-SYS, Crestron, Shure, Symetrix, Biamp, Extron and Lightware. A matching MAC
vendor and open TCP port may suggest a device family, but not an exact
product or active role. Model and live hostname fingerprints take precedence.
Ports includes successful TCP reachability probes (80/443) even when Scan
ports is disabled. Copy identity evidence and CSV include probe provenance
and rule priorities. Legacy, Common, Custom and the discovery request budget
are unchanged; the expanded AV profile is opt-in and can take longer.
Right-click a scanner row to Ping or Traceroute using the existing Tools tab.
See [AV-FINGERPRINTS.md](AV-FINGERPRINTS.md) for evidence sources and limits.
This candidate needs Windows compilation, offline fixture checks and field testing.

## Tools workflow (dev4)

Target IPv4 is editable. Click in the field or use its arrow to choose a
numerically sorted address from the current scan. Labels prefer hostname,
then model/identity (including its existing qualifiers), then MAC vendor
(explicitly labeled), then IP alone. Blank or generic unknown vendor values
are omitted. Unconfirmed status remains visible. The list ignores scanner visibility
filters and excludes retained history and saved/unverified inventory.
The target dropdown prefers left alignment below the field, with a maximum
width of 440 device-independent pixels. Long labels wrap, retain their full
text on hover, and scroll vertically; WPF may reposition the popup at a
monitor edge to keep it visible. Other dropdowns are unchanged.
Manually entered IPv4 addresses remain supported; selection never sends
a command by itself.

The command sender includes a persistent instructional label inside its
field and a live TCP/UDP destination label beside Send. Only the editable
ASCII/HEX text (plus the selected ASCII terminator) is transmitted.
The target and protocol are captured once when Send is clicked.
As before, Tools ping, traceroute and command sending use Windows routing;
the explicit TCP test uses the selected Scanner adapter. Only run
diagnostics or send commands to authorized devices.

Tools Ping uses four structured .NET ICMP status results instead of native
ping.exe aggregate statistics. Unreachable and timeout replies do not count
as successful echoes. No successful echoes means reachability is unconfirmed,
not necessarily that a device is offline. Cut, Copy, Paste, Undo, Redo and
Select all use themed menus in both palettes. The UI changes need Windows
build and interaction testing; the scanner engine is unchanged.

## Duplicate IP checks

Enable **Check duplicate IPs** before a scan. The extra verification stage runs only for observed dynamic neighbors on the selected local subnet. It uses the existing Windows neighbor-resolution API, which refreshes the selected entry, not the entire ARP table. Local addresses, default gateways and permanent/unknown neighbor entries are excluded.

- **Possible conflict**: at least two distinct MAC addresses returned by fresh resolutions in the same verification pass.
- **MAC changed**: one freshly resolved MAC differs from an earlier scan mapping; the earlier mapping may have been stale.
- **No conflict observed**: all three attempts succeeded with one MAC. This does not certify that the IP is unique.
- **Incomplete / Not checked**: verification failed in part or the neighbor was excluded.

Conflict status is separate from device reachability. Multiple MACs may also arise from failover, proxy ARP, or changing network topology. Windows normally retains a single neighbor mapping, so repeated resolution can miss duplicate devices. Verification may add scan time, and refreshes individual dynamic neighbor entries; test only on authorized networks.

See [roadmap](ROADMAP.md) for deferred profile protection.

## Build

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows. In the repository root, run:

```powershell
dotnet publish CoreyNet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Launch `publish/CoreyNet.exe`. The self-contained Windows x64 executable does not require a separate runtime installation. The build may need internet access for NuGet restore. GitHub Actions also builds the executable and uploads it as a workflow artifact. Artifacts are unsigned; follow your organization's software approval requirements.

### Verify a downloaded build

The Windows build workflow publishes the executable, MIT license, `SHA256SUMS.txt` and `BUILD-INFO.json` together. The executable's SHA-256 digest and source commit also appear in the corresponding GitHub Actions run summary.

After extracting the artifact, open PowerShell in that folder and run:

```powershell
Get-FileHash .\CoreyNet.exe -Algorithm SHA256
```

Compare the result with the digest in the original GitHub Actions run summary and `SHA256SUMS.txt` (hex letter case is immaterial). `BUILD-INFO.json` identifies the source commit, SDK and workflow run. These files support integrity and traceability; they are not a digital signature, independent security certification or corporate authorization. Do not bypass security controls. Obtain approval for use on managed devices and authorized networks.

## Offline vendor database

Every build includes the bundled IEEE registry snapshot in [Assets/ieee-oui.csv](Assets/ieee-oui.csv): 54,750 unique prefixes across MA-L, MA-M and MA-S. No separate download or online vendor lookup is required. See [vendor data provenance](VENDOR-DATA.md) for source attribution, counts and checksum.

Optional: run `Update-Vendors.ps1` if allowed by your organization to refresh the per-user registry in `%LOCALAPPDATA%\CoreyNet\oui.csv`. Restart CoreyNet to reload it. No recompilation is required. The application loads the bundled snapshot first, then a portable `oui.csv` next to the application if present, then the per-user override. Existing six-digit local files remain compatible. Local entries override matching prefixes; a more specific prefix still wins.

No vendor requests occur during scanning. A MAC vendor is the address-block assignee, not necessarily the device brand (for example, a TV may use a third-party network module). Model/identity remains separate and is derived from device evidence. Locally administered MAC addresses remain labeled as such.

## Privacy and limitations

No telemetry or cloud dependency is implemented. Preferences, saved IP profiles and opted-in project inventories are local under `%LOCALAPPDATA%\CoreyNet`. Do not commit these files, client inventories or logs. Network change detection is best effort, especially on similar gatewayless networks. Clear temporary inventory when moving between uncertain networks. Monitor ICMP non-response is not proof of a device outage. Scan and send commands only on networks and devices you are authorized to access. Test profile changes on isolated equipment first. No automatic rollback, installer or signed binary is provided.

## Status

Development preview: v0.8.5 adds longer MAC prefix matching and read-only link speed. v0.8.4 added optional duplicate-IP verification. Conflict detection requires controlled field testing with two devices sharing an IP. The v0.8.3 discovery engine remains unchanged. The preceding v0.8.2 retention correction was reported working in local testing. Full AV interoperability and network-transition/expiration edge cases still need field validation. The automated Windows build checks compilation, not real network behavior.

See [development history](CHANGELOG.md) for implementation notes and limitations. Licensed under the [MIT License](LICENSE).

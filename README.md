# CoreyNet

A local-first Windows network toolkit for professional AV commissioning. Built with C# and WPF on .NET 8. Current development baseline: **v0.8.2**.

## Features

- Local IPv4 subnet scanning with ARP, ICMP, TCP, DNS, NetBIOS, mDNS and SSDP discovery; optional deep lookup, ARP retries and port scanning.
- Offline MAC vendor lookup (optional IEEE MA-L registry), device identification, aliases, filtering and CSV export.
- Live results, evidence and reachability states, configurable temporary retention and visibility filters. Cache observations are not proof of live connectivity.
- Independent Ethernet-first static/DHCP profile manager; optional elevation, confirmation and Windows Settings fallback when disconnected.
- ICMP monitoring with latency, loss, dropout statistics and exportable event logs.
- Local project inventories, comparisons, basic IPv4 planning and network diagnostics.
- Blue-gray/light themes, adjustable text and saved column layouts.

## Build

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows. In the repository root, run:

```powershell
dotnet publish CoreyNet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Launch `publish/CoreyNet.exe`. The self-contained Windows x64 executable does not require a separate runtime installation. The build may need internet access for NuGet restore. GitHub Actions also builds the executable and uploads it as a workflow artifact. Artifacts are unsigned; follow your organization's software approval requirements.

## Optional offline vendor database

Run `Update-Vendors.ps1` from the source directory if allowed by your organization, then build, or use an existing compatible `oui.csv` in `%LOCALAPPDATA%\CoreyNet`. The registry is not included in this repository. No vendor requests occur during scanning. MAC vendor names can identify a component manufacturer rather than the actual device brand.

## Privacy and limitations

No telemetry or cloud dependency is implemented. Preferences, saved IP profiles and opted-in project inventories are local under `%LOCALAPPDATA%\CoreyNet`. Do not commit these files, client inventories or logs. Network change detection is best effort, especially on similar gatewayless networks. Clear temporary inventory when moving between uncertain networks. Monitor ICMP non-response is not proof of a device outage. Scan and send commands only on networks and devices you are authorized to access. Test profile changes on isolated equipment first. No automatic rollback, installer or signed binary is provided.

## Status

Development preview: v0.8.2 compiled and its corrected retention behavior was reported working in local testing. Full AV interoperability and network-transition/expiration edge cases still need field validation. The automated Windows build checks compilation, not real network behavior.

See [development history](CHANGELOG.md) for implementation notes and limitations. Licensed under the [MIT License](LICENSE).

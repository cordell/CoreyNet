# CoreyNet development history

Historical notes are preserved below. Later releases supersede earlier limitations and workflows. See README.md for current instructions.

## v0.8.7-dev5 — Grid tooltip polish
- Suppress empty and whitespace-only hover tooltips in the Scanner and Monitor grids.
- Preserve full-text tooltips for populated cells, including after grid cell reuse. No changes to scans, diagnostics, identity rules, port presets or target dropdown behavior. Windows UI verification pending.

## v0.8.7-dev4 — Target dropdown polish
- Prefer left-aligned placement below the Tools Target IPv4 input; use above-left when necessary and allow screen-edge adjustment.
- Bound the popup width, wrap long identity labels, and expose the full label on hover. Keep reachability and identity qualifiers visible.
- Apply only to the Tools target selector; numeric IP selection and all scanner, diagnostic and transmission logic are unchanged. Windows UI verification pending.

## v0.8.7-dev3 — Target dropdown identity fallback
- Label current-scan targets with hostname first, then model/identity, then MAC vendor, then IP alone.
- Preserve model evidence qualifiers and unconfirmed status; skip generic unknown and locally administered vendor labels.
- Richer labels are display-only; the editable target and command destination remain the numeric IPv4 address.
- No scanner engine, discovery, identification or command transmission changes. Windows build and UI verification pending.

## v0.8.7-dev2 — Tools usability and diagnostics
- Editable current-scan IP target dropdown with hostname/status labels; exclude saved and historical rows.
- Permanent command-sender hint and live target/port/protocol preview; never transmit instructional text.
- Structured four-attempt ICMP summary: only valid destination echo replies count. Report timeout, unreachable and probe errors separately.
- Explicit themed text-edit context menus and keyboard shortcut labels, in both palettes.
- No discovery, identity rule, port preset, or network permission changes. Windows build and field testing pending.

## v0.8.7-dev1 — AV identity and commissioning workflow
- Use existing successful TCP connections as evidence with matching MAC vendors. Distinguish a device family from an exact model or operational role.
- Expand AV port profile and recognizable hardware model/hostname patterns; keep Legacy, Common and Custom behavior.
- Retain TCP discovery and targeted verification results even when optional scanning is disabled. TCP refusal is not an open port.
- Copy identity evidence and CSV include rule priorities and port provenance. Do not carry forward an old identity over competing fresh model clues.
- Right-click Ping and Traceroute reuse the Tools tab. No new runtime dependencies, listeners, cloud access or automatic command transmission.
- Development candidate: Windows compilation, offline fixture checks and field regression pending.

## v0.8.6 - local device identity (development candidate)
- Preserve distinct SSDP advertisements from both existing searches; retain UPnP manufacturer, model, friendly name, nested device and service evidence.
- Separate advertised device manufacturer from MAC assignee; evidence-priority classifier distinguishes media renderer from TV and labels heuristics inferred.
- Add identity evidence clipboard action, manufacturer CSV and filtering. No additional probe budget, cloud access or new dependency.
- Pending local build, fixture tests and controlled network regression testing before publication.

## v0.8.5 — bundled offline vendor database
- Embedded the verified 54,750-prefix IEEE snapshot (MA-L 40,677; MA-M 6,729; MA-S 7,344) as a required build resource. New installations have vendor identification without a separate registry download.
- Retained optional local/portable overrides; updater writes only the per-user registry. Source attribution and checksum are documented in VENDOR-DATA.md and included in CI artifacts.
- No changes to scanning, profiles or network traffic. Application version remains 0.8.5.

## v0.8.5 — offline vendor accuracy and adapter link status
- IEEE MA-L, MA-M and MA-S registry updater; validates all three downloads before writing the combined registry. Longest-prefix lookup (36, 28, 24 bits); compatible with existing six-digit files. Local registry takes precedence, no online lookup while scanning.
- Title bar shows the selected scanner adapter and Windows-reported link speed, refreshed on selection and the existing local status timer. Read-only; no adapter settings changed and no throughput test.
- MAC assignees are not guaranteed product manufacturers; device-advertised identity remains separate. Windows runtime and updated registry download still need field verification.

## v0.8.4 — application branding
- Added an original multi-resolution Windows application icon (16–256 px), with editable SVG source. Embedded in the executable and WPF main window. No discovery or profile changes.

## v0.8.4 — optional duplicate IP detection
- Optional, default-off repeat fresh ARP resolution of observed dynamic neighbors, three attempts per eligible IP with eight concurrent targets.
- Separate IP conflict and evidence columns, MAC/vendor observations, red possible-conflict highlighting, filtering, clipboard and CSV export. A single changed MAC is marked separately; skipped/incomplete checks are visible.
- Ordinary scanner discovery and IP profile behavior are unchanged. No packet capture driver or automatic address changes.
- Deferred cross-subnet profile conflict protection documented in ROADMAP.md pending IT approval.
- Field test pending: controlled duplicate IP on an isolated authorized VLAN, non-conflicting devices, skipped gateway, failed probes, scan timing and normal-user operation.

## Build pipeline — integrity metadata
- Windows artifacts include an executable SHA-256 checksum and source commit/SDK/run metadata; the digest is also recorded in the Actions summary.
- Updated checkout, setup-dotnet and upload-artifact to Node.js 24-based major versions; checkout does not persist credentials. No scanner behavior or application version change.

## v0.8.3 — discovery reliability
- Automatic bounded verification of observed unconfirmed devices, after the fast discovery and identity passes: 1600 ms ICMP retry, TCP probes with 1400 ms timeouts (refusals indicate a response but never an open port).
- Uses Windows ResolveIpNetEntry2 for fresh local IPv4 neighbor resolution on eligible known-MAC rows, scoped to the chosen interface. Skips gateways, permanent/unknown entries, and off-link addresses; no whole-table flush. Failed/unavailable verification does not imply online status.
- Separate ARP reachable status, evidence, color and count. It is distinct from IP reachability (including possible proxy ARP), and fresh resolution renews retention age. Existing cached observations remain separate.
- Extra ARP sweep remains optional for unknown IP addresses. Last-known model/type retained with a label only for matching MACs; changed MAC clears inherited identity.
- Field validation pending: repeat scans on a non-ICMP IoT device and an intermittent ICMP responder; compare fresh ARP, IP responses, cached rows, timing, standard-user behavior and network changes. CI verifies compilation, not network behavior.

A local-first AV commissioning scanner. This is an initial source build, not a validated production release. No Windows compiler or test network was available in the authoring environment.

## Build on Windows
Install the Microsoft .NET 8 SDK (https://dotnet.microsoft.com/download/dotnet/8.0). Extract this folder, open PowerShell in it, and run `dotnet publish CoreyNet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish`. Alternatively run Build.ps1 if your organization's execution policy allows it. Launch publish/CoreyNet.exe. The self-contained executable does not require a separately installed runtime. The initial SDK restore may need internet access. No installer or signed executable is supplied.

## Included in source
- IPv4 local-subnet discovery, bounded concurrency, ARP/ICMP/TCP checks, reverse DNS, optional reverse mDNS PTR and NetBIOS lookups. Optional service port list. Basic TCP probes on 80/443 run even with port listing disabled. Windows routing determines ICMP/DNS paths. Not every device responds to these protocols.
- Adapter selection, saved static/DHCP profiles, confirmed elevation using Windows netsh. Test these on an isolated adapter first. No rollback, duplicate check or tray support yet.
- Manual and optional timed scans, editable aliases/rooms/notes, filtering, HTTP/HTTPS links, CSV export.
- ICMP-only selected-device monitoring, manual log export; no ICMP response does not prove a device is offline.
- Named local inventory, independent opt-in save/reload, JSON export and baseline comparison. One automatic inventory per project; manually export protected baselines separately.
- Basic /24 address planner, starting at .41 by default, marks observed addresses rather than guaranteeing free addresses.
- Diagnostics and a basic TCP/UDP sender under Tools. Commands may change device state; use only on authorized systems. Tool output is collected at command completion.

## Not yet implemented
Full vendor discovery, comprehensive offline OUI database, SNMP, LLMNR, SSDP, service-browsing mDNS, Dante/AES67, LLDP, multicast analysis, routed scanning, duplicate-IP detection, tray shortcuts, secondary IPs, automatic rollback, full snapshot history, Excel native export, CSV import, multiple VLAN planning, overlap checks, installer and signing. Vendor column accepts an optional local oui.csv beside the executable, with lines in `001122,Vendor name` format (no header). No database is bundled. No testing of Windows network behavior has been performed.

Use only on networks you are authorized to scan; test with nonproduction gear first. Respect employer software and network policies. Local preferences, profiles and opted-in inventory are stored in %LOCALAPPDATA%\CoreyNet. No telemetry or cloud integration is implemented.

## v0.2 changes
- Corrected NBSTAT response parsing (including zero-question responses and group-name filtering).
- Optional extra ARP attempt; also retry if ping/TCP succeeds but MAC is missing.
- Evidence column distinguishes ARP-only observations (potentially cached) from ICMP/TCP responses.
- CIDR accepted in Start / CIDR (End ignored in this mode); still local subnet only.
- Scan duration, fresh name and MAC counts; alternating rows; locally administered MAC indication.
- Vendor registry loader supports embedded or adjacent oui.csv. No registry is bundled in this archive: run `powershell -NoProfile -File .\Update-Vendors.ps1` if permitted, then build. This retrieves IEEE MA-L prefixes only, not MA-M/MA-S. No vendor requests during scans. Locally administered does not necessarily mean randomized.
- Existing project data remains in the same local folder. Cached names require a matching known MAC.
- SSDP, expanded mDNS service browsing, dark mode and device classification are deferred. Windows compilation and live scanning require validation.

## v0.3 changes
- Discovery rows appear as probes finish, followed by hostname/port updates. Existing live status counter remains. Stop retains current rows; partial scans are not automatically saved.
- Separate discovery and identification stages; bounded 64 discovery operations and 48 synchronous ARP workers. Optional retry pass targets only addresses missed in the first pass. Native ARP calls can still take several seconds; speed improvements require Windows measurements.
- ARP-only devices labeled ARP observed, not confirmed online. Inventory comparison includes these observations; they are not proof of current reachability.
- SSDP multicast query collects advertised SERVER strings into a separate Advertised service column; these are not hostnames. No device-description URL is fetched. mDNS reverse PTR requests unicast replies; full DNS-SD service browsing remains pending.
- Vendor loader handles UTF-8 BOM. Full IEEE MA-L registry remains optional; run Update-Vendors.ps1 before publishing to embed it. No registry bundled because network retrieval was unavailable.
- Windows build and live network performance remain unverified. All prior tabs retained.

## v0.4 changes
- Standard discovery uses bounded asynchronous ICMP/TCP probes and reads the Windows IPv4 neighbor table in batches, filtered by the selected adapter. ARP-only entries may be stale. Standard mode no longer calls SendARP for every address, so some silent devices may require Retry ARP.
- Dedicated bounded native ARP workers retry missing MACs even in standard mode; optional Retry ARP also targets unknown addresses. Identification overlaps those workers. Native ARP calls cannot be interrupted mid-call; Stop waits for outstanding native calls.
- Numeric IP insertion order throughout scans; existing manual column sorting is reset when a scan starts and restored as an available action after stopping or finishing.
- Optional prior hostname retention in Settings, off by default; only matching MAC addresses qualify, and the method is labeled Cached. Cached names are excluded from fresh name counts.
- IEEE MA-L registry still not bundled: network retrieval failed in the authoring environment. Run `powershell -NoProfile -File .\Update-Vendors.ps1` from this directory before publishing, if permitted, to embed the registry. The app never downloads vendor data during scans.
- No Windows compiler available here; source and archive inspection only. Test on authorized nonproduction networks first.

## 0.5 changes and validation
- IP Profiles has its own adapter selector; Ethernet is selected on startup even without an IP or cable. No automatic Wi-Fi fallback. Confirm the target by name before applying.
- Normal mode invokes a narrowly scoped elevated copy of CoreyNet for a validated IPv4 profile change; its netsh child commands inherit elevation. Settings offers a manual Restart as administrator option. No UAC policies are changed. Profile changes may partially succeed if a later command fails; verify the resulting adapter configuration.
- Deep scan retries unresolved names independently of ARP retry, and collects a second SSDP response window after initial discovery. These changes are intended to improve identification reliability; no guarantee of responses from sleeping devices.
- ARP retry worker limit increased from 32 to 48; measure performance on your authorized test subnet. Standard discovery logic unchanged.
- Preserve your existing 0.4 executable. Run Update-Vendors.ps1 or copy your existing oui.csv into this source directory before publishing, so the registry is embedded. No registry is included in this archive.
- Windows build and live network behavior have not been verified in this environment. Test normal and elevated profile changes on an unplugged or isolated Ethernet adapter first; check Wi-Fi stays unchanged.

## v0.6 — profile verification and device identification
- Keep v0.5 as a known working baseline. No new package dependencies or target framework changes. .NET 8, Windows x64.
- DHCP first uses the existing netsh command, then explicitly removes remaining **manual IPv4 addresses** in the selected interface's persistent and active stores and enables DHCP. IPv4 DNS is reset to automatic. Selecting DHCP intentionally removes all manually assigned IPv4 addresses on that interface, including secondary static addresses. Other interfaces and IPv6 are not targeted. No global resets or UAC policy changes. The app keeps its confirmation and optional restart-as-admin mode.
- IPv4 address and DHCP mode are checked against both Windows policy stores after applying. A disconnected interface can be verified without a lease. A connected interface without a preferred DHCP-origin address is reported as waiting for a lease. The status line updates link state, active IP/mask, gateway and DNS every two seconds. Windows command error text is captured; failures may leave a partial configuration, so check the status before proceeding. Gateway and DNS are displayed but are not independently verified against the profile.
- Device type and model/identity columns: read-only heuristics use observed hostnames, vendor and advertised service strings. In deep mode, a bounded HTTP request may retrieve UPnP descriptions only from a literal IPv4 address matching the advertising peer on the selected subnet. No proxies, redirects, credentials, external URLs or XML DTDs. Inferred models are marked as such; types are heuristic, not authoritative. Unknown devices are left blank. No vendor-specific proprietary discovery yet. CSV includes new columns. Hostnames remain independent of device descriptions.
- Columns button shows/hides columns, and visibility is saved on exit. Existing drag/reorder/resize behavior retained; only visibility is persisted. Settings offers a dark scanner table (native controls and other tabs remain light).
- Vendor registry can now persist at %LOCALAPPDATA%\CoreyNet\oui.csv. Run Update-Vendors.ps1 once, if allowed, or copy the existing processed oui.csv from v0.4 next to the project before publishing. The embedded or adjacent registry will be copied into local data on first use. No registry is included in this archive; no downloads during scans. Settings shows loaded prefix count.
- Test disconnected DHCP restoration first: on a nonproduction Ethernet interface, unplug the cable, apply Extron, apply DHCP, check the verification message, plug into a known DHCP-enabled switch/router, and confirm the address is DHCP-origin. Also test connected static/DHCP switches and confirm Wi-Fi remains unchanged. If Windows rejects a policy-store operation, capture the exact error message. The Windows build and PowerShell behavior have not been executed in the authoring environment; performance impact of optional description requests is not measured.

## v0.6.1 maintenance update (supersedes the v0.6 profile workflow)
- When the selected adapter is disconnected, Apply offers Windows network settings instead of running profile commands; Ethernet opens `ms-settings:network-ethernet`. No changes are attempted by CoreyNet in that case. The helper also checks link state immediately before executing.
- Restored the simpler connected-adapter netsh commands from v0.5. Removed the extra PowerShell commands, blanket manual IPv4 deletion and invalid PersistentStore DHCP check. Microsoft documents DHCP mode as persistent across reboots but stored only in ActiveStore.
- Verification reads fresh .NET Windows interface data, checks DHCP mode and active manual addresses or the requested static IP and mask, and polls for up to five seconds. DHCP without a lease is reported separately. Gateway/DNS and persistent address storage are not independently verified. Network commands each have a 12-second timeout; partial changes are possible on failure. Normal mode still requests one elevation; administrator mode retains the app confirmation only.
- No scanner changes. All v0.6 device classification, theme, column and vendor features retained. No vendor registry included; the existing local registry is reused.
- Test disconnected popup (Yes opens settings, No does nothing), then connected Extron -> DHCP, and confirm Wi-Fi unchanged. Windows build and live verification are not available in the authoring environment.

## v0.7 — monitor selection and presentation
- Monitor > Monitor selected devices opens a modal picker populated from all rows in the current scanner inventory, including rows hidden by the scanner filter. Selected scanner rows are prechecked on first use; current watch targets are prechecked thereafter. Select all, clear selection, add a manual IPv4 address, choose a 1/2/5/10/30 second interval, then OK. Cancel makes no changes. During monitoring, reopening the picker can add/remove targets without resetting statistics for retained targets. Starting after Stop begins a new session; the exportable event log remains in memory until exit. ICMP status, sent/received/lost, min/max/average/current RTT, dropouts and observed no-response duration are shown. Initial non-response is not counted as a dropout. A missed ICMP response is not proof of an outage, and duration is sampled rather than exact. Monitor uses Windows routing, not a bound adapter; use only authorized targets. No monitoring runs automatically.
- App-level light/dark palette now covers tabs, text inputs, buttons, menus, picker and both tables. Native Windows title bar, system dialogs, and some OS control template states may retain system styling. Scanner headers have explicit separators, padding and default widths. Width, order and visibility are saved at exit; reset columns in Settings. Device type display includes small text glyphs (not exported to CSV).
- Settings > Port scan profile: Legacy (unchanged prior default), Common, AV, Custom. Only used when Scan ports is checked; up to 64 comma-separated TCP ports for Custom. AV profile is a generic shortlist, not a guarantee that a particular device uses those ports. Discovery probe ports and hostname/ARP/SSDP logic remain unchanged; custom port lists can increase scan time and traffic. Port choice and custom list persist on exit.
- Local PC model read from Windows hardware BIOS registry, if available; NIC vendor remains separate. Nest, Espressif and AI-Link can receive broad inferred categories, not assumed hardware models. No guessing exact models from chip vendor or MAC alone.
- ProfileChanges.cs is unchanged from 0.6.1. Offline vendor database at %LOCALAPPDATA%\CoreyNet\oui.csv is reused; no need to copy it again if already loaded. No registry or binary bundled.
- Windows compilation and UI/network testing are still required. Keep 0.6.1. Test monitor picker from scanner results, cancel, manual entry, add/remove while running, stop, export, dark/light switches, resize/reorder and relaunch, then compare default port scan and connected/disconnected profile behavior on an authorized test network.

## v0.7.1 — blue-gray readability and visual polish
- Preserves the v0.7 network, device classification, profile operations, port selection, and monitoring logic. Only presentation, version, and the larger-text preference have changed.
- Explicit WPF templates for tabs, non-editable dropdowns, checkboxes, buttons, menus and scrollbars, instead of relying on the Windows light-theme control backgrounds. Both light and blue-gray dark themes are supported. Native title bars and Windows system dialogs remain OS-controlled.
- Warm off-white text on navy-blue surfaces, stronger column separators, slightly larger rows/headers, default 14 device-independent pixels for text, and Settings > Larger text (16 px). The text-size option persists in existing local settings. Existing layouts, saved profiles, inventories and vendor data are retained. Table cells use ellipsis and hover tooltips for clipped values. Top control groups wrap on smaller windows.
- Test first: launch, choose dark mode, read the selected adapter and dropdown entries, switch tabs, choose Monitor devices, test keyboard navigation, scroll both axes, open the Columns menu, switch light/dark, enable larger text and relaunch. Compare scan/monitor/profile behavior with v0.7. No Windows WPF compiler/runtime was available in the authoring environment; XML well-formedness, source diffs and archive integrity are checked, not compilation or rendered behavior. Keep the v0.7 executable as fallback.


## v0.7.2 — independent Monitor selection
- New monitoring sessions start with every device unchecked, regardless of highlighted Scanner rows or the last stopped session. When editing an active session, only current watch targets are prechecked, to retain their statistics unless deliberately removed. Manual entry, Select all, Clear selection and Cancel remain available.
- No scanner, theme, device identification, IP profile, or monitoring sampling changes. Windows compilation and live testing remain unverified. Test by highlighting a Scanner row, opening the Monitor picker, verifying all boxes are clear, selecting a different device, and reopening the picker during the active session. Stop and reopen to verify a clean selection.

## v0.8 — evidence and temporary inventory retention
- Scanner display checkboxes (Cached, Unreachable, Previously seen) filter the existing inventory without a rescan; text filter also applies. Defaults are cached and unreachable visible, previously seen hidden. Status colors, counts, Neighbor state and Last confirmed seen columns added. CSV exports the underlying inventory, including hidden rows, with evidence and timestamp. The Monitor picker still lists the underlying inventory. Settings and column layout persist locally.
- Windows x64 GetIpNetTable2 reads the selected interface's neighbor states. If the API fails, the prior table reader provides valid cached MACs with unknown state. Reject zero, broadcast, multicast and malformed MACs; failed probes with no valid MAC and no known prior device are not new devices. A known prior device can be shown as unreachable even if Windows no longer has its MAC. Online requires current ICMP/TCP, validated NetBIOS response, SSDP reply, or local adapter evidence. DNS/mDNS names alone are not treated as independent proof of reachability. Direct SendARP evidence is separate from neighbor-table evidence, but can still be cached by Windows; it is not automatically promoted to Online. No OS cache flush or extra administrator requirement.
- Temporary history is in RAM, keyed by IP and MAC (or IP when no valid MAC is available); no new history file. Cached observations never advance the expiration age. Default 15 minutes from last confirmed response, or first unconfirmed observation if never confirmed. A repeated expired cache-only row is suppressed until fresh confirmation, including on subsequent scans. Options: Next scan, 5/15/30/60 minutes, 24 hours, Session. Online rows represent the last scan, not ongoing reachability; only a new scan or monitor tests that again. Expiration happens at scan completion and during idle periods, not while editing a grid cell. Explicitly saved project files are not deleted or aged out. Explicit inventory reload labels rows Saved / unverified and they are not automatically merged into fresh scans. Existing opt-in automatic save/reload remains.
- Network scope uses adapter ID, IPv4, mask, default gateway IP and gateway MAC when known, plus Windows address/availability-change events and periodic scope checks. A detected transition cancels current scans and monitoring, clears temporary rows, disables automatic inventory saving until deliberately enabled again, and quarantines previously observed IP/MAC pairs so stale Windows cache entries do not immediately reappear as current observations. Settings > Clear temporary inventory provides a manual reset. No OS network cache is cleared. This is best-effort: identical gatewayless networks or a transition missed by Windows cannot always be distinguished automatically, and Windows may supply old cache entries from before launch. Clear temporary inventory when moving between uncertain networks; select a project explicitly before saving. A change on another interface can conservatively stop a scan. The event log is retained until exit, and saved project files remain intact.
- Existing discovery worker counts/timeouts, vendor loading, profile implementation, theme templates and monitor sampling remain unchanged. New Windows API handling and scope/retention behavior need Windows compilation and testing; no runtime or binary available in the authoring environment. Test filters, repeat scans, expiration (use Next scan or 5 minutes), an intermittent device, adapter change and same-subnet network transition. Keep v0.7.2 as fallback. No performance claims until measured.

## v0.8.1 — retention maintenance
- Includes the missing System.ComponentModel import for ICollectionViewLiveShaping.
- Clear temporary inventory and detected network changes now reset all temporary age records rather than creating a global IP/MAC quarantine that can suppress legitimate cache-only rows in subsequent scans. The Windows ARP cache itself is not cleared; a new scan may observe old OS entries and labels them conservatively. Within a scope, repeated unconfirmed cache observations still do not extend their original retention lifetime.
- Corrected gateway-learning comparison to match the four-field network key; learning an unknown gateway MAC alone should no longer cause a false scope change. Other network-change events remain conservative.
- Completion status reports observed rows excluded by retention, separately from visibility filtering. To test: choose 15 minutes or Session, clear temporary inventory, scan, toggle all visibility checkboxes. Repeat and check totals. Deliberately expired rows are not restored by visibility filters.
- Discovery engine, monitor, theme and IP profiles unchanged. Windows compilation and runtime behavior not tested here.

## v0.8.2 — current observation versus historical retention
- Fixes the policy error where valid current-scan observations were deleted by the historical expiration rule. The latest scan snapshot keeps every accepted observation, including unconfirmed cache-only rows, until replaced by another scan or cleared. Expired absent history is still removed. Next scan mode expires absent history only. Online status is unchanged: a MAC alone does not prove a live device.
- Aged cache is an independent visibility toggle (default on so no observations are silently lost). To hide aged current rows, uncheck Aged cache; Cached and Unreachable filters also apply. The Retention column and summary identify aged rows. Reading a cache entry again does not renew the first/last confirmed timestamp. The timer updates aged labels and filters when thresholds pass. When Windows no longer reports an aged device, it disappears on the next scan. With Aged cache on, Windows-reported stale entries may still appear, explicitly marked as aged. This is deliberate; the app cannot infer from silence alone whether a device has left. No Windows ARP changes.
- Test: with 15 minutes and all four filters checked, clear temporary inventory and scan; observed count must equal current observations. Repeat with Next scan retention and all four checked; current observations must remain visible on repeat scans. Test 5-minute retention with a cache-only row; after aging, toggle Aged cache off/on without scanning. Disconnect a known device, rescan, check historical expiration; network change still clears temporary history. Export includes underlying rows, including hidden observations, with Retention column.
- No Windows compile/runtime available here. Network.cs differs only by the added display property on Device, not discovery behavior. Profile, monitor, theme and neighbor API code unchanged.

# Offline AV identity fingerprints (v0.8.7-dev1)

The rules are local source tables, not an online database. They consume observed
model/advertisement text, a live hostname, the IEEE MAC assignee, and TCP
connections that actually succeeded. They do not send service commands or
check credentials. TCP port numbers suggest services but do not prove them.

| Assignee pattern | TCP ports | Family-level inference | Vendor reference |
|---|---:|---|---|
| QSC / Q-SYS | 1702, 1710 | Q-SYS Core-capable device | [Q-SYS external control APIs](https://help.qsys.com/q-sys_10.1/Content/External_Control_APIs/External_Control_APIs_Overview.htm) |
| Crestron | 41794, 41796 | Crestron control-capable device | [Crestron Home port reference](https://docs.crestron.com/en-us/8525/Content/Ports.htm) |
| Shure | 2202 | Shure audio device | [Shure control connection reference](https://service.shure.com/Service/articles/en_US/Knowledge/crestron-amx-connection-problems-to-shure-products) |
| Symetrix | 48631 | Symetrix audio device | [Symetrix control overview](https://docs.symetrix.co/control/index.html) |
| Biamp | 12003, 61451 | Tesira audio device | [Tesira network ports and protocols](https://support.biamp.com/Tesira/Control/Tesira_network_ports_and_protocols) |
| Extron | 4503, 4522 | Extron AV device | [Extron NAV network ports](https://media.extron.com/public/download/files/userman/68-3596-01F-NetworkPorts-Protocols-and-License.pdf), [TouchLink Pro guide](https://media.extron.com/public/download/files/userman/68-2405-01_B.pdf) |
| Lightware | 6107 | Lightware AV device | [Lightware LW3 protocol reference](https://assets.prod.pim.lightware.com/assets/File-Downloads/Guides-and-Manuals/User-Manual/HTML/UCX-TPX_series/ch8-4-2-general-rules.html) |

Sources were consulted during development, not accessed by CoreyNet at runtime.
Not all firmware versions, NICs, or family members listen on these ports.
Extron 4502 is UDP discovery; it is intentionally excluded. Common ports 80,
443, 22 and 23 alone cannot identify a specific AV product.

## Model patterns and priorities

ModelFingerprints.cs holds initial family-name patterns. Hardware model clues
are stronger than port-family clues; ambiguous short names need supporting
vendor/platform context. The rules are heuristics and need field validation.
Some Core-capable models can operate in peripheral mode, and NV-32-H can run
in Core or peripheral mode. See [Core 24f hardware reference](https://help.qsys.com/Content/Hardware/Processing/Core_24f.htm)
and [NV-32-H modes](https://help.qsys.com/Content/Application_Integration/NV_Series_Endpoint_Application/NV-32-H_Endpoint_Core_Mode_Usage.htm).
A hardware category is not a determination of the running design/mode.
Absent TCP ports do not prove peripheral mode.

Priorities: recognizable advertised/model tokens 90; live hostname tokens 75;
vendor-correlated port hints 60–65. Existing UPnP role and consumer-device
priorities are retained. A generic Tesira token is a lower-priority family clue.
A difference of less than ten between competing types withholds a type.
These scores are not a probability or authentication result. Repeated packets
and duplicate ports do not add scores. No model is inferred from a port alone.
Preserved local names marked Cached do not constitute live hostname evidence.

## Port profile

Legacy and Common remain unchanged. AV includes the fingerprint ports plus
the previous AV profile. Custom still uses only the user's specified optional
TCP ports. The existing TCP/80 and TCP/443 reachability probes and targeted
verification run as before. Their successful connections now appear in Ports
even with Scan ports unchecked. The Ports column is the union of successful
connections observed during the current scan; it is not an exhaustive list or
continuous state. Copy identity evidence and CSV report the observation source.
A TCP refusal remains reachability evidence during verification, never an open
port. The additional AV-profile probes run only when Scan ports is enabled.
Expansion may increase scan duration and device connection load; test on
authorized networks and compare with the same profile settings.

## Field validation

- Recheck previously successful consumer identification and hostnames.
- Compare existing AV scanner settings and timing with ports disabled.
- Select Settings > Port scan profile > AV, then enable Scan ports.
- Check anonymous Extron control processors and touch panels against the
  actual installation. Shared Extron ports cannot distinguish those products.
- Check Biamp SERVER-IO and expanders; family-only inference is expected
  without a discriminating name/model. Check Q-SYS Core and peripheral modes.
- Check right-click Ping and Traceroute switch to Tools and target the row.
  Windows diagnostics use the OS routing table, not a forced scan adapter.
- Verify retained older rows are explicitly historical. Review copied evidence
  for actual open ports and candidates. Keep client inventories private.

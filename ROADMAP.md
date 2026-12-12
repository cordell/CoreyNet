# CoreyNet roadmap

## Deferred — static IP profile conflict protection

Revisit after formal IT/security approval. Before applying a static IP profile, check for an occupied address on the selected Ethernet/VLAN broadcast domain, even when the adapter's existing IPv4 subnet differs from the proposed subnet.

- Evaluate RFC 5227-style ARP probes and Windows duplicate address detection (DAD), including permissions and any approved packet capture dependencies.
- Consider explicit DAD conflict reporting and safe restoration of previous settings, including DHCP, DNS and gateway, after a failed assignment.
- Do not treat an ordinary off-subnet ping or cached ARP lookup as proof that an address is free.
- No pre-assignment probe, automatic rollback, new driver, or profile workflow change is authorized for the current release. Test on an isolated authorized network before adding this functionality.

The optional duplicate-IP scan in v0.8.4 is a separate best-effort feature.

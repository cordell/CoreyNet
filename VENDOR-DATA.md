# Vendor registry data

The bundled `Assets/ieee-oui.csv` is a compact derivative of the IEEE Registration Authority public MAC assignment listings, using only assignment prefixes and organization names (not postal addresses or any scanned device inventory).

Sources: [IEEE Registration Authority public listings](https://standards.ieee.org/products-programs/regauth/).

- MA-L: https://standards-oui.ieee.org/oui/oui.csv
- MA-M: https://standards-oui.ieee.org/oui28/mam.csv
- MA-S: https://standards-oui.ieee.org/oui36/oui36.csv

Imported 2026-12-12 from the three supplied public CSV files; repeated prefixes consolidated. Unique entries: 40,677 (24-bit), 6,729 (28-bit), 7,344 (36-bit), total 54,750.

SHA-256 of the bundled UTF-8, LF-terminated file:
`08def2b8f011a2e4156b5d967e512065b04cccb458cea6ef41154be01e7869a0`

IEEE is the source of the registry data; CoreyNet does not claim authorship or IEEE endorsement. Debian's [ieee-data copyright file](https://sources.debian.org/src/ieee-data/20240722/debian/copyright) documents IEEE's statement that it does not claim copyright in or restrict distribution of the public OUI listing, while encouraging users to obtain updates directly from IEEE. The CoreyNet MIT license covers the application code, not a claim of ownership over registry data.

The snapshot is not a live registry and may become outdated. Vendor matches identify the MAC assignment holder, not necessarily the end product manufacturer.

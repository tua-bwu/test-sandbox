# Known findings and open questions

## Confirmed project facts

- The legacy tmsVU documentation identifies mp3infp as its tag-information provider.
- The documentation says the bundled DLL was renamed to `vis_tmsVU_mp3infp.dll` to avoid interference with other applications.
- The intended change is to keep the original `vis_tmsVU.dll` unchanged and replace only the companion DLL.
- Tag writing is not required for this project; read-only behavior is the target.
- The user reports that MP3 and several older formats display correctly, while an iTunes-origin ALAC `.m4a` displays only the filename.
- A previous speculative patch did not change the observed behavior. Its assumptions about an MP4 type number/API path are rejected as unverified.

## Public M4A / ISO BMFF metadata structure

A common iTunes-style metadata path is:

```
file
└── moov
    └── udta
        └── meta
            ├── hdlr
            └── ilst
                ├── ©nam
                │   └── data
                ├── ©ART
                │   └── data
                ├── ©alb
                │   └── data
                ├── ©day
                │   └── data
                ├── ©gen
                │   └── data
                └── trkn
                    └── data
```

The exact nesting can vary. A parser must not assume that every file uses only this one path.

Typical iTunes item identifiers:

| Atom | Meaning |
|---|---|
| `©nam` | Title |
| `©ART` | Artist |
| `©alb` | Album |
| `aART` | Album artist |
| `©day` | Date/year |
| `©gen` | Genre |
| `©cmt` | Comment |
| `©wrt` | Composer |
| `trkn` | Track number and total (structured binary value) |
| `disk` | Disc number and total (structured binary value) |
| `covr` | Cover art (future scope) |

The ALAC codec data and the M4A metadata are separate concerns. This task requires metadata parsing, not ALAC audio decoding.

## Parser requirements

- Handle 32-bit atom sizes, extended 64-bit sizes, and size-zero atoms.
- Validate every atom boundary and reject overflow/truncated structures safely.
- Walk nested boxes without assuming a fixed order.
- Account for the FullBox version/flags preamble in `meta`.
- Locate `ilst` and parse each item’s `data` atom.
- Interpret the data type and locale fields before decoding payloads.
- Decode text according to the declared type; do not assume all payloads are UTF-8.
- Parse `trkn` and `disk` as structured values rather than text.
- Skip unknown atoms safely.

## ABI questions — unresolved

No implementation should claim compatibility until these are verified from the actual binaries:

- Exact mp3infp exports and ordinals used by tmsVU.
- Calling convention and stack cleanup.
- Exact argument and return types.
- ANSI/UTF-8/UTF-16 behavior and code-page assumptions.
- Buffer sizes, ownership, lifetime, and release rules.
- Whether `GetType` / `GetValue` are the only required calls.
- Whether the original DLL relies on initialization or configuration calls.
- Whether tmsVU expects a particular version response or format identifier.

Previous exploratory notes mentioned names such as `mp3infp_GetType`, `mp3infp_GetValue`, `mp3infp_Load`, and `mp3infp_GetVer`. Treat these as leads only until confirmed against the binary export table and call sites.

## References

- Apple Developer Documentation: Metadata atom ('meta')
  https://developer.apple.com/documentation/quicktime-file-format/metadata_atom
- Apple Developer Documentation: Metadata item list atom ('ilst')
  https://developer.apple.com/documentation/quicktime-file-format/metadata_item_list_atom
- Apple Developer Documentation: Metadata item atom
  https://developer.apple.com/documentation/quicktime-file-format/metadata_item_atom
- Mutagen MP4 implementation (open-source parser reference)
  https://github.com/quodlibet/mutagen/blob/master/mutagen/mp4/__init__.py
- Library of Congress: ISO Base Media File Format overview
  https://www.loc.gov/preservation/digital/formats/fdd/fdd000079.shtml

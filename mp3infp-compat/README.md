# mp3infp compatibility layer (research scaffold)

This directory starts the read-only replacement-DLL investigation for tmsVU.

## Current status

- Target host: Winamp 5.9.2, 32-bit plugin environment.
- Original tmsVU binary is to remain unchanged.
- Intended replacement filename: `vis_tmsVU_mp3infp.dll`.
- First format extension under investigation: iTunes-style MP4/M4A metadata, including ALAC-in-M4A files.
- The existing mp3infp ABI is **not yet verified**. This scaffold is deliberately not a drop-in replacement and must not be installed in the Winamp plugins directory.

The current CI target is named `mp3infp_compat_probe.dll`. It only verifies that a 32-bit Windows DLL can be built by GitHub Actions. It exports no mp3infp functions and is not runtime-compatible.

## Planned implementation sequence

1. Record the exact imports and calls made by the original `vis_tmsVU.dll`.
2. Verify the original `vis_tmsVU_mp3infp.dll` export names, ordinals, calling conventions, parameter layouts, return values, string encoding, and memory ownership.
3. Implement only the read APIs actually called by tmsVU; omit tag writing and UI/property-sheet APIs unless evidence shows they are required.
4. Preserve existing formats by delegating to a known-good parser or implementing compatible read paths.
5. Add a bounded ISO Base Media File Format box walker and iTunes metadata reader.
6. Test against real sample files and the unchanged tmsVU plugin before renaming the output to `vis_tmsVU_mp3infp.dll`.

## Build

The GitHub Actions workflow builds the probe as a Win32 DLL using MSVC. The resulting artifact is a build-system check only, not a usable replacement plugin.

# DiscForge

LCARS-inspired Windows optical media authoring studio.

**v0.2 developer preview — virtual recording only.** Physical recording, calibration and LightScribe are not implemented. Hybrid packages are separate audio and data-session files, not a single burn-ready image. Artwork geometry is estimated; optical appearance and physical compatibility are unverified.

## Features

- Import album folders and inspect track duration and nominal CD capacity.
- Prepare 44.1 kHz, 16-bit stereo WAV files and CUE sheets.
- Open existing DiscImage TOML projects, preview artwork, build virtual hybrid packages and verify encoded artwork.

## Build

Windows and .NET 10 SDK are required. From the repository root:

```powershell
dotnet build src/DiscForge/DiscForge.csproj -c Release
dotnet run --project src/DiscForge/DiscForge.csproj
```

Install FFmpeg and FFprobe separately and add them to PATH, or set `DISCFORGE_FFMPEG` and `DISCFORGE_FFPROBE` to their executable paths. For hybrid operations install DiscImage v0.5.2 separately and set `DISCFORGE_DISCIMAGE` to its executable path. Import your own album or select an existing hybrid project. Audio exports are saved under Documents/DiscForge/Exports. Hybrid outputs are placed beside the selected project.

The public source is adapted from the local prototype to remove machine-specific paths. This adaptation has not yet been build-tested on Windows. The artwork editor, icon integration and installer are planned.

## External projects

- [FFmpeg](https://ffmpeg.org/) — audio processing; licensing depends on the build.
- [DiscImage](https://github.com/shiftz300/discimage) — external hybrid artwork encoding and verification tool. See upstream licensing terms.
- [CDImage](https://github.com/arduinocelentano/cdimage) — earlier research/prototyping reference.

No third-party executables, personal media or calibration test packages are included. External projects retain their own licenses. DiscForge's own license is pending selection; public availability does not imply an open-source license grant.

## Roadmap

Interactive artwork editing, synchronized album/project views, application icon, build validation, and eventual physical-media testing.

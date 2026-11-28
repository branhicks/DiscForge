# DiscForge — Optical Media Studio

![Beta](https://img.shields.io/badge/status-BETA-orange) ![Windows x64](https://img.shields.io/badge/platform-Windows%20x64-blue)

> **BETA / ACTIVE DEVELOPMENT:** DiscForge is experimental software. Physical recording can permanently alter media. Use expendable discs for testing, verify results, and report problems through GitHub Issues. Features in development builds are not necessarily available in published releases.


**A Windows application for preparing audio CDs and experimenting with custom artwork encoded into optical media.**

DiscForge brings album preparation, disc capacity analysis, artwork preview and experimental hybrid disc authoring into one LCARS-inspired desktop workspace. It is designed for music collectors, optical-media enthusiasts and anyone interested in exploring creative uses of recordable CDs.

[Download for Windows](https://github.com/branhicks/DiscForge/releases/latest) · [Report an issue](https://github.com/branhicks/DiscForge/issues)

## Current release: v0.2.4

DiscForge is an early developer preview, not a finished burning application. **Physical audio and hybrid recording remain disabled. Experimental LightScribe labeling uses the installed manufacturer runtime.** You can prepare audio and create virtual hybrid packages without consuming a blank disc.

## What you can do today

- **Prepare audio CDs:** Import folders containing FLAC, WAV, MP3 or M4A audio, inspect track durations and estimate remaining capacity on an 80-minute CD.
- **Export audio:** Convert tracks into 44.1 kHz, 16-bit stereo PCM WAV files and create a CUE sheet for downstream authoring.
- **Explore disc artwork:** Open existing DiscImage TOML projects and preview their artwork.
- **Experiment with hybrid media:** Create virtual audio/data-session packages and verify encoded artwork using the external DiscImage engine.
- **LightScribe labeling (experimental):** Import a square disc image, adjust grayscale contrast and darkness, and open the original LightScribe print options. Requires a compatible drive, label-side media and installed LightScribe System Software; Nero is not required. Physical results are not yet validated.
- **Check for updates:** Check GitHub for newer stable releases, manually or at an optional 30-minute interval.
- **Enjoy a distinctive interface:** A dark, amber-and-purple LCARS-inspired workspace with a custom DiscForge application icon.

Hybrid authoring explores patterns encoded into the recording area of optical media. It is distinct from conventional printed labels and LightScribe labeling. Current artwork geometry is estimated, and physical appearance and playback compatibility are not yet validated.

## Hardware Compatibility & Testing

[**Submit your drive compatibility report**](https://github.com/branhicks/DiscForge/issues/new?template=hardware-compatibility.yml) | [Browse submitted hardware reports](https://github.com/branhicks/DiscForge/issues?q=is%3Aissue+%22%5BHardware%5D%22+in%3Atitle)

Help expand our community hardware compatibility database by sharing your drive model, firmware, media and actual test results.

### Primary development drive

| Specification | Details |
| --- | --- |
| Manufacturer / model | LG / Hitachi-LG UH12LS28 (HL-DT-ST BDDVDRW UH12LS28) |
| Firmware observed | 1.02 |
| Interface | Internal SATA |
| Blu-ray read | Up to 12x |
| DVD read / write | Up to 16x |
| CD read / write | Up to 48x |
| CD-RW write | Up to 24x |
| DVD dual-layer write | Up to 8x |
| Blu-ray write | Not supported by this drive |
| LightScribe | Supported |
| Test OS | Windows 11 x64 |
| Driver | Microsoft cdrom.sys, 10.0.26100.10021, signed |
| Optical class filters | None observed |
| LightScribe runtime | Original x86 system software and labeling service installed |

Hardware capabilities are manufacturer specifications, not DiscForge burn-test results. See [LG support](https://www.lg.com/us/support/product/lg-UH12LS28.AVAU10B), [owner's manual](https://www.manualslib.com/manual/3123867/Lg-Uh12ls28.html?page=4), and [published speed specifications](https://www.newegg.com/lg-model-uh12ls28-oem-internal/p/N82E16827136232).

### Development build validation (2026-11-28)

| Operation | Result |
| --- | --- |
| Native LightScribe test-dot engraving | Four successful physical tests |
| Draft and Best engraving quality | Physically tested |
| Automatic ejection | Verified |
| Animated recording monitor | Working in development build |
| Native status and cancellation API | Error 101; investigation ongoing |
| Full-label engraving | Not yet validated |
| Standalone x64 helper | Compiled; read-only detection and idle status tested |
| CD/DVD data and audio burning | Not yet physically validated |
| Blu-ray burning | Requires another drive |

These results apply to the unpublished v0.2.5 development code unless otherwise stated. The published v0.2.4 feature set remains unchanged. Compatibility with other drives is unknown.

Hardware reports are welcome: include model, firmware, Windows version, media type, operation and result. Do not include device serial numbers or private paths.

## Download and install

Visit [GitHub Releases](https://github.com/branhicks/DiscForge/releases/latest) and choose:

| Package | Purpose |
| --- | --- |
| Windows Setup EXE | Per-user installation, Start menu shortcut, optional desktop shortcut and uninstall support |
| Portable ZIP | Extract and run without installing |
| SHA256SUMS.txt | Verify the downloaded package's integrity |

Both Windows x64 packages include the .NET runtime. The installer is currently unsigned; Windows may display a publisher warning. Checksums verify file integrity, not publisher identity.

## External tools

DiscForge currently requires separately installed tools for media processing:

| Tool | Purpose | Configuration |
| --- | --- | --- |
| [FFmpeg](https://ffmpeg.org/) | Audio conversion | `DISCFORGE_FFMPEG` or PATH |
| FFprobe (included with FFmpeg builds) | Audio duration analysis | `DISCFORGE_FFPROBE` or PATH |
| [DiscImage](https://github.com/shiftz300/discimage) v0.5.2 | Experimental hybrid artwork processing | `DISCFORGE_DISCIMAGE` or executable beside DiscForge |

DiscForge first checks its own Engines/FFmpeg and Engines/DiscImage folders. External binaries are not yet bundled. Set each environment variable to the full path of its executable if necessary. Restart DiscForge after changing environment variables.

## Getting started

1. Launch DiscForge and choose **Import Album** to select your music folder.
2. Review track durations and capacity.
3. Choose **Prepare Audio CD** to export the WAV files and CUE sheet. Original audio files remain unchanged.
4. For hybrid experiments, choose **Open Hybrid Project** and select an existing DiscImage TOML project.
5. Use **Preview Artwork**, **Create Virtual Disc** and **Verify Virtual Disc** as appropriate.

Audio exports are saved under Documents/DiscForge/Exports. Hybrid output is placed beside the selected project. Audio and hybrid projects are currently loaded separately.

## LightScribe Studio v0.2.4

New artwork controls: gamma, inversion, rotation, mirroring, media-color preview and three presets. The 32-bit Windows PowerShell bridge provides read-only drive and progress queries. Native engraving is not enabled; use Compatibility Print Options to record through the installed manufacturer runtime. Color simulation is illustrative. Native quality, copy count and ejection controls are reserved for a future release.

## Limitations and safety

- No physical audio or hybrid burning or media calibration yet. LightScribe labeling is experimental; verify the manufacturer preview and drive before pressing Print. Engraving is permanent.
- Hybrid output consists of separate session files, not a single validated burn-ready image.
- Optical appearance, recording geometry and consumer-player compatibility remain experimental.
- Nominal audio capacity does not guarantee that a hybrid layout will fit.
- Do not use virtual packages to burn physical media without independent validation.

## Development roadmap

- Native project files restoring audio, artwork and settings together.
- Album metadata, track editing and configurable export locations.
- Integrated artwork editor, disc templates and capacity visualization.
- BIN/CUE authoring, physical recording and verification after calibration and testing.
- Optional Docker updater for background release downloads (local prototype tested; public distribution pending).
- Authenticated updates, quiet installation, restart and rollback.

These are planned capabilities, not promises of availability in the current release. Docker is not required to use DiscForge.

## Build from source

Requires Windows and the .NET 10 SDK.

```powershell
dotnet build src/DiscForge/DiscForge.csproj -c Release
dotnet run --project src/DiscForge/DiscForge.csproj
```

GitHub Actions builds self-contained Windows x64 packages and an Inno Setup installer for stable version tags. Installer configuration is in `installer/DiscForge.iss`.

## Credits and licensing

DiscForge uses external tools and builds on research into optical-media artwork:

- [FFmpeg](https://ffmpeg.org/) — audio processing; licensing depends on the build.
- [DiscImage](https://github.com/shiftz300/discimage) — external hybrid artwork encoding and verification.
- [CDImage](https://github.com/arduinocelentano/cdimage) — earlier research and prototyping reference.

Third-party executables and personal music or artwork projects are not bundled. External projects retain their own licenses. Original DiscForge material is licensed for use under the [User Agreement](legal/USER-AGREEMENT.txt); public source availability does not imply an open-source license grant.

DiscForge is an independent project and is not affiliated with the owners of Star Trek or LCARS-related trademarks.

## Support development

If you enjoy DiscForge and would like to support its independent development, [make a voluntary donation via PayPal](https://paypal.me/branhicks6449). Donations are entirely optional.


## Legal

[User Agreement](legal/USER-AGREEMENT.txt) | [Privacy Notice](legal/PRIVACY.txt) | [Third-Party Notices](legal/THIRD-PARTY.txt)

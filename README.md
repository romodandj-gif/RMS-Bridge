# RMS Bridge

A Windows beatgrid and hot cue editor for DJs who prepare MP3 sets for Traktor.

**Vlad Positive · Romodan Music Space · #ForDJs**

## 4.2.0 Beta 1 · Snap and MixMeister Fusion export

**[Download Windows x64 (.exe)](https://github.com/romodandj-gif/RMS-Bridge/raw/refs/heads/main/downloads/4.2.0-beta.1/RMS_Bridge_4.2.0_Beta1_Windows_x64.exe)** · [Portable ZIP](https://github.com/romodandj-gif/RMS-Bridge/raw/refs/heads/main/downloads/4.2.0-beta.1/RMS_Bridge_4.2.0_Beta1_Windows_x64.zip) · [Developer kit](https://github.com/romodandj-gif/RMS-Bridge/raw/refs/heads/main/downloads/4.2.0-beta.1/RMS_Bridge_4.2.0_Beta1_Developer.zip)

[Экспорт в MixMeister Fusion](docs/MixMeister-Fusion.ru.md) · [Презентация PDF](downloads/4.2.0-beta.1/RMS_Bridge_4.2.0_Fusion_RU.pdf) · [Release notes](docs/RELEASE-4.2.0-beta.1.md) · [SHA-256](downloads/4.2.0-beta.1/SHA256SUMS.txt)

Pause, select a grid step above the waveform and click near the beat. **Snap** moves the cursor to the nearest whole beat, half, quarter or eighth of a beat. Press **H** to set a Hot Cue. Hold **Alt** when releasing the mouse to place the cursor freely.

![RMS Bridge test view showing the MixMeister Fusion button, the 1/8 beat setting and grid lines before the first anchor](docs/rms-bridge-snap-fusion.png)

The **MixMeister Fusion** button in RMS Bridge exports two experimental MMP projects. Open `01_Grid.mmp` to check BPM and measure anchors, then compare the cue positions in `02_Cues_TEST.mmp` with `Markers.csv`. The projects reference local MP3 paths. Pad numbers and Traktor details stay in the XML project.

**Test with copies of your MP3s.** Opening these files in Fusion and playing audio on Windows still need real-world testing. Please report the Fusion version, BPM, Snap step and timestamp of any mismatch in [Discussions](https://github.com/romodandj-gif/RMS-Bridge/discussions). Keep your music and private file paths off public threads.

## What it does

- Import MP3 files, folders and M3U or M3U8 playlists. Local tracks stay in playlist order.
- Check the beatgrid against the waveform and metronome. Align the grid to the cursor or add a grid anchor.
- Set up to eight hot cues per track.
- Save an XML project for later editing or export a Traktor NML playlist. The original MP3 files stay unchanged.

## Windows installation

Choose [stable 4.1.0](https://github.com/romodandj-gif/RMS-Bridge/releases/tag/v4.1.0) for regular use or [4.2.0 Beta 1](downloads/4.2.0-beta.1) to test Snap and Fusion export.

Download the Windows x64 EXE or portable ZIP. Run the EXE in a writable folder, or extract the whole ZIP and run `RMSBridge.exe`. The unsigned beta runs in its own folder alongside 4.1.0 and requires .NET Framework 4.8. The interface supports Russian, English and Ukrainian.

## Keyboard shortcuts

| Key | Action |
| --- | --- |
| Ctrl + O | Add MP3 files |
| Ctrl + L | Import an M3U or M3U8 playlist |
| Space | Play or pause |
| M | Toggle the metronome |
| J | Align the beatgrid to the cursor |
| G | Add a grid anchor |
| H | Set a hot cue in the next free slot |
| 1–8 | Jump to a hot cue |
| Ctrl + Z | Undo an edit |
| Ctrl + S | Save an XML project |
| F1 | Show help |

## Before importing into Traktor

Back up your collection. If you want to keep existing Traktor cues and loops, load the original NML before editing and export to a new file.

## Build and tests

The [source directory](source) contains the 4.2 update, including the grid algorithm, interface integration, MMP writer and Windows launcher. The [pack directory](pack) contains the compiled 4.1.0 components used by this build. Their original source is unavailable. See [third-party notices](pack/THIRD_PARTY.txt).

On Linux x64, install Mono with mcs, Windows Forms, System.Drawing, libgdiplus, Mono.Cecil 0.11, Bash, GCC and Python 3. Check the paths in `env`. From a clean checkout, run `bash rebuild.sh`. The Windows ZIP and EXE appear in `output/`. See [build instructions in Russian](DEVELOP_RU.txt).

The tests use an isolated fixture for the audio engine. They check 7,000 cursor positions, toolbar hit targets at five window sizes, both MMP byte streams and portable extraction. For MMP format research, the project used [CueMeister's example files and parser](https://github.com/liesen/CueMeister/tree/18e6109837d199008bb7fdc6195c266955a0efc4). No music or third-party MMP projects are bundled.

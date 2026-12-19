# FSLTL Downscaler

A free Windows tool that reduces the texture size of **FSLTL Traffic Base** for **MSFS 2020** and **MSFS 2024**. It also updates `layout.json` and `manifest.json`, so MSFS loads the package without any further steps.

Example: FSLTL 1.7.3 with the VATSIM add-on at 1024 px shrinks from 55.9 GB to 5.9 GB.

**Download:** [FSLTL Downscaler on Flightsim.to](https://flightsim.to/addon/119267/fsltl-downscaler-smaller-fsltl-textures-more-fps-in-msfs-2024)

## How to use

1. Close MSFS and the FSLTL Installer.
2. Unzip the archive to any folder, for example your Desktop. Don't put it into your Community folder.
3. Double-click `FSLTL-Downscaler.exe`.
4. The tool finds FSLTL for MSFS 2020 and MSFS 2024 automatically. If you have both, click "Change" to switch. If FSLTL isn't found, click "Change" and select the `fsltl-traffic-base` folder inside your Community folder. Linked folders (e.g. Addon Linker) are supported.
5. Choose a texture size: 2048 (High quality), 1024 (Recommended) or 512 (Max performance). The tool shows the resulting size before you start. Click "Downscale".
6. On your first run, choose how the original textures are kept. "Folder" is preselected and recommended. See [Safety](#safety) for the options.

Click "Restore original" to put the original textures back. If you downscaled more than once (e.g. first 1024 px, then 512 px), all runs are undone in one go. A progress bar shows how far it is. A ZIP backup is unpacked for this and needs the full size of the originals as free space. A second run only backs up textures that aren't in the backup yet, so it takes almost no extra space.

Something isn't working? Open "Advanced options", click "Copy diagnostics" and paste the text into your comment on Flightsim.to or into a GitHub issue. It contains folder paths, which may include your Windows user name. If a run without backup was interrupted, the tool shows "Repair package". It brings `layout.json` and `manifest.json` back in line with the textures on disk.

## FSLTL Installer

Since version 1.7.3, FSLTL comes with its own installer. FSLTL Downscaler works with packages installed this way, including the optional VATSIM add-on. It sits in the same `fsltl-traffic-base` folder and is downscaled along with the rest.

* **Don't click "Repair" in the FSLTL Installer.** After a downscale the installer says that files are missing or damaged and offers "Repair". That's expected: the installer compares every file with its own list, and the downscaled textures no longer match. "Repair" downloads the full-size textures again and undoes the downscale.
* **After an FSLTL update** (or a repair) the full-size textures are back. Just run the tool again. The tool tells you when an old backup from before the update is left over and offers to delete it.
* The tool doesn't change the installer's file `fsltl-install-state.json`.
* Close the FSLTL Installer before you downscale or restore. The tool checks this.

## How it works

* **Textures with mipmaps:** the top mip levels are removed and the DDS header is adjusted. No recompression and no quality loss.
* **Textures without mipmaps:** decoded, resized with a box filter and recompressed in their original format with a full mipmap chain ([BCnEncoder.Net](https://github.com/Nominom/BCnEncoder.NET)).
* Textures are only ever made smaller. The aspect ratio and the format stay the same.
* In `layout.json` only the `size` and `date` entries of the changed textures are updated. Everything else stays byte-identical.
* Target sizes: 2048, 1024 or 512.

## Safety

* Before your first run you choose how the originals are kept. You can change this later under "Advanced options".
  * **Folder** (recommended, preselected): fast, takes as much space as the originals.
  * **ZIP**: compressed after the run, FSLTL textures shrink to about a fifth. Every file is checked against its original before the folder is removed. An existing folder backup can be converted later with "Compress to ZIP".
  * **No backup** (not recommended, at your own risk): originals are deleted, "Restore original" isn't possible. To get them back, use "Repair" in the FSLTL Installer or reinstall FSLTL.
* With a folder or ZIP backup, every original file is moved to `FSLTL-Downscaler-Backup` next to your Community folder before anything is replaced. If FSLTL is linked into the Community folder, the backup is created on the same drive as the real FSLTL folder. If you move the FSLTL folder later, the tool still finds its backup. Disk space is only freed once you delete the backup with the "Delete backup" button. After that, "Restore original" is no longer possible.
* No internet access, no admin rights, no telemetry.
* If Windows denies access to the FSLTL folder ("Windows doesn't allow the tool to open manifest.json"), the folder's permissions don't include your Windows user. This happens when it was copied from another PC or drive, or created by a program that ran as administrator, often with FSLTL linked in from another drive. Give your user Full control under Properties > Security of the real FSLTL folder. The tool itself still needs no admin rights.
* Windows 10 or 11, 64 bit. No installation needed.
* The program isn't code-signed yet. If Windows SmartScreen appears, click "More info" and then "Run anyway". You can check the file against the SHA256 checksum on the download page.
* Some antivirus programs may warn about a brand-new release, because unsigned files don't have a reputation yet. Each release on Flightsim.to links a VirusTotal scan of `FSLTL-Downscaler.exe`.

## Uninstall

FSLTL Downscaler has no installer. To remove it completely:

1. If you want your original textures back, click "Restore original" first. This isn't possible after a run with "No backup". In that case, reinstall FSLTL.
2. Delete the `FSLTL-Downscaler-Backup` folder next to your Community folder.
3. Delete `FSLTL-Downscaler.exe`.
4. Delete the settings folder `%APPDATA%\FSLTL-Downscaler`.

## What about AIG?

FSLTL Downscaler supports FSLTL Traffic Base only. Support for AIG isn't planned. The AIG package folder contains a file named "DON'T MOVE OR MODIFY ANYTHING IN THIS DIRECTORY". AIG's `Copyright.txt` also says that installed files must not be modified without the written permission of the author. I respect that.

## Building from source

Requires the .NET 10 SDK.

```powershell
powershell -ExecutionPolicy Bypass -File .\build-release.ps1
```

The script creates the EXE, the release ZIP and the SHA256 checksums in the `release` folder. Local builds aren't signed.

Official releases are built by GitHub Actions (`.github/workflows/release.yml`) from this repository.

| Project | Purpose |
|---|---|
| `src/FsltlDownscaler.Core` | Texture processing, layout.json and manifest.json, backup and restore |
| `src/FsltlDownscaler.Gui` | Windows Forms user interface |
| `src/FsltlDownscaler.Cli` | Command line version for testing |

## Code signing policy

FSLTL Downscaler isn't code-signed at the moment. Free code signing through the [SignPath Foundation](https://signpath.org/) open source program is planned for a later version.

Official releases are built by GitHub Actions from this repository. Every release comes with the SHA256 checksum of `FSLTL-Downscaler.exe`.

Once signing is available, only these GitHub Actions builds will be signed. Every signing request will be approved by hand.

* Authors and reviewers: [lukas-em](https://github.com/lukas-em)
* Approvers: [lukas-em](https://github.com/lukas-em)

**Privacy:** This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

## Made with AI

The program code, the description and the preview graphics were created with the help of AI (Claude by Anthropic). The idea, all testing in MSFS 2024 and the in-sim screenshots are my own. The tool contains no AI-generated textures.

## Disclaimer

Use at your own risk. This tool changes files of your FSLTL installation. Unless you choose "No backup", it keeps a backup of every original file. It comes without any warranty.

FSLTL Downscaler isn't affiliated with FSLTL and doesn't contain or distribute any FSLTL files.

## License

[MIT](LICENSE) · by [FranklinFjM](https://flightsim.to/profile/FranklinFjM)

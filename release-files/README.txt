FSLTL Downscaler
by FranklinFjM
https://flightsim.to/profile/FranklinFjM

WHAT IT DOES
Reduces the texture size of FSLTL Traffic Base for MSFS 2020 and MSFS 2024 and
updates layout.json and manifest.json, so MSFS loads the package without any
further steps.
Example: FSLTL 1.7.3 with the VATSIM add-on at 1024 px shrinks from
55.9 GB to 5.9 GB.
Less VRAM use, more FPS at busy airports. The traffic itself stays the same.

HOW TO USE
1. Close MSFS and the FSLTL Installer.
2. Unzip this archive to any folder, for example your Desktop.
   Don't put it into your Community folder.
3. Double-click FSLTL-Downscaler.exe.
4. The tool finds FSLTL for MSFS 2020 and MSFS 2024 automatically. If you
   have both, click "Change" to switch. If FSLTL isn't found, click "Change"
   and select the fsltl-traffic-base folder inside your Community folder.
   Linked folders (e.g. Addon Linker) are supported.
5. Choose a texture size and click "Downscale".

WINDOWS SMARTSCREEN
The program isn't code-signed yet. Windows may show "Windows protected your PC".
Click "More info" and then "Run anyway". You can check the file against the
SHA256 checksum on the download page.

BACKUP AND DISK SPACE
The original textures are moved to a folder called "FSLTL-Downscaler-Backup"
next to your Community folder. If FSLTL is linked into the Community folder,
the backup is created on the same drive as the real FSLTL folder. Disk space is
only freed once you delete the backup with the "Delete backup" button.
Keep it until you're sure everything works in MSFS. After
deleting it, "Restore original" is no longer possible.

Under "Advanced options" you can choose how the originals are kept:
- Folder: fast. The backup takes as much space as the original textures.
- ZIP: the originals are compressed after downscaling. FSLTL textures shrink
  to about a fifth (55 GB to roughly 10 GB). This takes a few extra minutes.
  Every file is checked against its original before the folder is removed.
  An existing folder backup can be compressed with "Compress to ZIP".
- No backup: the originals are deleted. This frees the most space, but
  "Restore original" isn't possible. To get the full-size textures back,
  use "Repair" in the FSLTL Installer or reinstall FSLTL.

UNDO
Click "Restore original" to put the original textures back. If you
downscaled more than once (e.g. first 1024 px, then 512 px), all runs are
undone in one go. A ZIP backup is unpacked for this and needs the full size
of the originals as free space. A second run only backs up textures that
aren't in the backup yet, so it takes almost no extra space.

FSLTL INSTALLER
FSLTL 1.7.3 and newer come with their own installer. The tool works with it,
including the optional VATSIM add-on, which is downscaled along with the rest.
- Don't click "Repair" in the FSLTL Installer. After a downscale it says that
  files are missing or damaged. That's expected, the downscaled textures no
  longer match its file list. "Repair" downloads the full-size textures again.
- After an FSLTL update (or a repair) the full-size textures are back. Run the
  tool again. It shows when an old backup from before the update is left over
  and offers to delete it. It can't be restored into the new FSLTL version.
- Close the FSLTL Installer before you downscale or restore.

PROBLEMS
Click "Advanced" and then "Copy diagnostics". Paste the text into your comment
on Flightsim.to. It contains folder paths, which may include your Windows user
name. Nothing is sent anywhere by the tool.

If the tool says Windows doesn't allow it to open manifest.json, the
permissions of the FSLTL folder don't include your Windows user (common when
FSLTL is linked in from another drive). Right-click the real FSLTL folder,
Properties > Security, and give your user Full control for the folder and
everything in it. The tool itself doesn't need admin rights.

UNINSTALL
Delete FSLTL-Downscaler.exe. Settings are stored in %APPDATA%\FSLTL-Downscaler.

REQUIREMENTS
Windows 10 or 11, 64 bit. No installation, no admin rights, no internet needed.

USE AT YOUR OWN RISK
This tool changes files of your FSLTL installation. It keeps a backup of every
original file, but it comes without any warranty. See LICENSE.txt.

MADE WITH AI
This tool was written with the help of AI (Claude by Anthropic) and tested by
the author.

FSLTL Downscaler isn't affiliated with FSLTL and doesn't contain or distribute
any FSLTL files.

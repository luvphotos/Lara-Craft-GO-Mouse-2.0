# Mouse-move for Lara Croft GO

An unofficial add-on for the Steam version of Lara Croft GO on Mac and Windows. Move your mouse, or slide a finger on your trackpad, and Lara steps that way. You don't need to click and drag.

- **In a level**, the pointer is hidden and locked in place, and moving the mouse moves Lara, just like a drag in the original game.
- **Press M, or click**, to get the normal pointer back so you can click things.
- **Press M again** to go back to mouse-move.
- In menus and on the map, the pointer works normally.

It works with any mouse, trackpad or laptop touchpad, and it needs no Accessibility or other system permissions.

## Install

1. Install Lara Croft GO from Steam. The installer stops if it can't find the game.
2. Quit the game.
3. Download the zip for your computer from the [latest release](../../releases/latest) and unzip it.
4. Double-click **Install.command** (Mac) or **Install.bat** (Windows).

The downloads include everything they need, so you don't have to install anything else.

### First-run warnings

The downloads aren't signed with a paid Apple or Microsoft developer certificate, so your computer will ask you to confirm the first time:

- **Mac:** if macOS says it can't verify the file, open **System Settings → Privacy & Security**, scroll down and click **Open Anyway**. You may need to do this once for `Install.command` and once for the program in the `bin` folder.
- **Windows:** if you see "Windows protected your PC", click **More info → Run anyway**.

All the code is in this repository, and each release lists SHA-256 checksums for its downloads.

## Uninstall

Double-click **Uninstall.command** (Mac) or **Uninstall.bat** (Windows). This restores the game's original file and removes the add-on. Steam's **Verify integrity of game files** also restores the original.

## How it works

- The installer finds the game in your Steam library, including libraries on other drives, and refuses to run while the game is open.
- It backs up the game's `Assembly-CSharp.dll` to `Assembly-CSharp.dll.original`, then adds one call at the start of the game's input update, and puts `LaraMouse.dll` (the add-on) next to it.
- Each frame, the add-on reads mouse movement. Once you've moved far enough, it passes that direction to the movement function the game already uses for a controller's joystick, so Lara follows the game's own path rules.
- If the game's code isn't what it expects, the installer stops with "This version of the game isn't supported" and changes nothing.

The installer only edits **your own copy** of the game. It doesn't download or send anything. This repository and the release downloads don't contain any of the game's files or code.

## Good to know

- After a Steam update or a "Verify integrity of game files", run the installer again.
- Tested on macOS (Apple silicon). The Windows build is untested.
- The tuning values (how much movement makes one step, and the repeat delay) are at the top of [`src/LaraMouse/LaraMouse.cs`](src/LaraMouse/LaraMouse.cs).

## Building from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download) and a Steam copy of the game. The add-on is compiled against your copy's game files, which are only used as references and aren't included in the output.

```bash
./scripts/build-release.sh            # or pass the game's Managed folder as the first argument
```

The Mac and Windows zips are written to `dist/`.

## Disclaimer

This is a fan-made mod. It isn't made, approved or supported by the game's developers or publishers. Lara Croft and Lara Croft GO are trademarks of their respective owners. Editing game files may go against the game's license, so use it at your own risk.

## License

[MIT](LICENSE) © 2026 Cor. This covers only the code in this repository.

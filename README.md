# Notification

A small Windows program that shows the text from `message.txt` in a window with an OK button.

![Screenshot](screenshot.png)

## Use

Keep `MessageWindow.exe` and `message.txt` in the same folder and run the .exe.
To show a different file, pass its path: `MessageWindow.exe C:\path\to\file.txt`

## Tags

| Tag | Effect |
| --- | --- |
| `[RED]...[/RED]` | Color. Any standard .NET color name works, such as `BLUE` or `DARKRED`. |
| `[BOLD]...[/BOLD]` | Bold |
| `[SIZE=16]...[/SIZE]` | Text size in points, from 6 to 96 |

Tags can be upper or lower case, and can be nested. A tag that is never closed applies to the
end of the text. Other text in square brackets is shown as written.

## Build

Run `build.bat`. It uses the C# compiler included with 64-bit Windows (.NET Framework 4).

The program has been tested on Linux with Mono, but not yet on Windows.

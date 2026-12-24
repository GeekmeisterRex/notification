# Notification

A small Windows program that shows the text from `message.txt` in a window titled "Notification", with an
OK button. Tags in the text file set the color, weight, size and alignment of the text, and the
background color of the window, and can change the text on the button.

![Screenshot](screenshot.png)

## Use

Keep `MessageWindow.exe` and `message.txt` in the same folder and run the .exe.
To show a different file, pass its path: `MessageWindow.exe C:\path\to\file.txt`
Put quotes around a path that has spaces in it.

Click the button, or press Enter or Esc, to close the window. The text file is read once, when the program
starts, so run it again to see changes. If the file can't be read, the window says so and shows the path it tried.

To exit without showing a window when the text file is missing or can't be read, add `/no-error`:
`MessageWindow.exe /no-error`. It also works together with a path.

## Window size

The window opens in the center of the screen and grows to fit the text. It gets wider when a large font
or a long line would otherwise wrap, up to 80% of the screen width and height. Beyond that, lines wrap
and the text scrolls.

![Screenshot with a large heading](screenshot-large-text.png)

## Tags

| Tag | Effect |
| --- | --- |
| `[RED]...[/RED]` | Color. See [all 140 colors](#colors). |
| `[BOLD]...[/BOLD]` | Bold |
| `[SIZE=16]...[/SIZE]` | Text size in points, from 6 to 96 |
| `[CENTER]...[/CENTER]` | Centers the text in the window |
| `[BACKGROUND=NAVY]` | Background color of the whole window, using any of [the same colors](#colors) |
| `[BUTTON=Exit]` | Text on the button instead of "OK", always in bold |

Tags can be upper or lower case, and can be nested. A tag that is never closed applies to the
end of the text. Other text in square brackets is shown as written. A line with only tags on it takes up
no space in the window, so you can put tags on lines of their own.

`[CENTER]` can hold one line or several, and other tags can go inside it. Centered text always gets a line
of its own: if there is other text on the same line, or another `[CENTER]`, the program starts a new line
between them.

`[BACKGROUND=...]` can go anywhere in the file and needs no closing tag. If there is more than one,
the last one wins. Text without a color tag turns white on a dark background and black on a light one.
Text with a color tag does the same if its color is too close to the background to read, such as `[BLUE]`
on `NAVY` or `[RED]` on `DARKGREEN`.

`[BUTTON=...]` also goes anywhere and needs no closing tag, and the last one wins. The text can have spaces
and punctuation, but not square brackets or line breaks. The button gets wider to fit it. Clicking it closes
the window, whatever it says.

For example:

```
[BACKGROUND=NAVY]
[BUTTON=Exit]
[CENTER][SIZE=16][BOLD]Reminder[/BOLD][/SIZE][/CENTER]

The office closes at [ORANGE][BOLD]3 PM[/BOLD][/ORANGE] today.
[CENTER][YELLOW]Please save your work[/YELLOW] before you leave.[/CENTER]
```

![Screenshot with a navy background, centered lines and an Exit button](screenshot-background.png)

## Colors

These are all the color names you can use as tags. Close each one with a slash, as in
`[DARKRED]...[/DARKRED]`. The same names work as background colors, as in `[BACKGROUND=DARKRED]`.
Names have no spaces. The hex codes are only for reference and can't be used as tags.

The window is white unless you set a background. Light text colors such as `[YELLOW]`, `[GOLD]` or `[LIME]`
are too hard to read on white, so they are shown in black. Set a darker background to use them.

![Chart of all the colors](colors.png)

| Tag | Hex | Tag | Hex | Tag | Hex | Tag | Hex |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `[ALICEBLUE]` | #F0F8FF | `[DARKSLATEGRAY]` | #2F4F4F | `[LIGHTSALMON]` | #FFA07A | `[PALEVIOLETRED]` | #DB7093 |
| `[ANTIQUEWHITE]` | #FAEBD7 | `[DARKTURQUOISE]` | #00CED1 | `[LIGHTSEAGREEN]` | #20B2AA | `[PAPAYAWHIP]` | #FFEFD5 |
| `[AQUA]` | #00FFFF | `[DARKVIOLET]` | #9400D3 | `[LIGHTSKYBLUE]` | #87CEFA | `[PEACHPUFF]` | #FFDAB9 |
| `[AQUAMARINE]` | #7FFFD4 | `[DEEPPINK]` | #FF1493 | `[LIGHTSLATEGRAY]` | #778899 | `[PERU]` | #CD853F |
| `[AZURE]` | #F0FFFF | `[DEEPSKYBLUE]` | #00BFFF | `[LIGHTSTEELBLUE]` | #B0C4DE | `[PINK]` | #FFC0CB |
| `[BEIGE]` | #F5F5DC | `[DIMGRAY]` | #696969 | `[LIGHTYELLOW]` | #FFFFE0 | `[PLUM]` | #DDA0DD |
| `[BISQUE]` | #FFE4C4 | `[DODGERBLUE]` | #1E90FF | `[LIME]` | #00FF00 | `[POWDERBLUE]` | #B0E0E6 |
| `[BLACK]` | #000000 | `[FIREBRICK]` | #B22222 | `[LIMEGREEN]` | #32CD32 | `[PURPLE]` | #800080 |
| `[BLANCHEDALMOND]` | #FFEBCD | `[FLORALWHITE]` | #FFFAF0 | `[LINEN]` | #FAF0E6 | `[RED]` | #FF0000 |
| `[BLUE]` | #0000FF | `[FORESTGREEN]` | #228B22 | `[MAGENTA]` | #FF00FF | `[ROSYBROWN]` | #BC8F8F |
| `[BLUEVIOLET]` | #8A2BE2 | `[FUCHSIA]` | #FF00FF | `[MAROON]` | #800000 | `[ROYALBLUE]` | #4169E1 |
| `[BROWN]` | #A52A2A | `[GAINSBORO]` | #DCDCDC | `[MEDIUMAQUAMARINE]` | #66CDAA | `[SADDLEBROWN]` | #8B4513 |
| `[BURLYWOOD]` | #DEB887 | `[GHOSTWHITE]` | #F8F8FF | `[MEDIUMBLUE]` | #0000CD | `[SALMON]` | #FA8072 |
| `[CADETBLUE]` | #5F9EA0 | `[GOLD]` | #FFD700 | `[MEDIUMORCHID]` | #BA55D3 | `[SANDYBROWN]` | #F4A460 |
| `[CHARTREUSE]` | #7FFF00 | `[GOLDENROD]` | #DAA520 | `[MEDIUMPURPLE]` | #9370DB | `[SEAGREEN]` | #2E8B57 |
| `[CHOCOLATE]` | #D2691E | `[GRAY]` | #808080 | `[MEDIUMSEAGREEN]` | #3CB371 | `[SEASHELL]` | #FFF5EE |
| `[CORAL]` | #FF7F50 | `[GREEN]` | #008000 | `[MEDIUMSLATEBLUE]` | #7B68EE | `[SIENNA]` | #A0522D |
| `[CORNFLOWERBLUE]` | #6495ED | `[GREENYELLOW]` | #ADFF2F | `[MEDIUMSPRINGGREEN]` | #00FA9A | `[SILVER]` | #C0C0C0 |
| `[CORNSILK]` | #FFF8DC | `[HONEYDEW]` | #F0FFF0 | `[MEDIUMTURQUOISE]` | #48D1CC | `[SKYBLUE]` | #87CEEB |
| `[CRIMSON]` | #DC143C | `[HOTPINK]` | #FF69B4 | `[MEDIUMVIOLETRED]` | #C71585 | `[SLATEBLUE]` | #6A5ACD |
| `[CYAN]` | #00FFFF | `[INDIANRED]` | #CD5C5C | `[MIDNIGHTBLUE]` | #191970 | `[SLATEGRAY]` | #708090 |
| `[DARKBLUE]` | #00008B | `[INDIGO]` | #4B0082 | `[MINTCREAM]` | #F5FFFA | `[SNOW]` | #FFFAFA |
| `[DARKCYAN]` | #008B8B | `[IVORY]` | #FFFFF0 | `[MISTYROSE]` | #FFE4E1 | `[SPRINGGREEN]` | #00FF7F |
| `[DARKGOLDENROD]` | #B8860B | `[KHAKI]` | #F0E68C | `[MOCCASIN]` | #FFE4B5 | `[STEELBLUE]` | #4682B4 |
| `[DARKGRAY]` | #A9A9A9 | `[LAVENDER]` | #E6E6FA | `[NAVAJOWHITE]` | #FFDEAD | `[TAN]` | #D2B48C |
| `[DARKGREEN]` | #006400 | `[LAVENDERBLUSH]` | #FFF0F5 | `[NAVY]` | #000080 | `[TEAL]` | #008080 |
| `[DARKKHAKI]` | #BDB76B | `[LAWNGREEN]` | #7CFC00 | `[OLDLACE]` | #FDF5E6 | `[THISTLE]` | #D8BFD8 |
| `[DARKMAGENTA]` | #8B008B | `[LEMONCHIFFON]` | #FFFACD | `[OLIVE]` | #808000 | `[TOMATO]` | #FF6347 |
| `[DARKOLIVEGREEN]` | #556B2F | `[LIGHTBLUE]` | #ADD8E6 | `[OLIVEDRAB]` | #6B8E23 | `[TURQUOISE]` | #40E0D0 |
| `[DARKORANGE]` | #FF8C00 | `[LIGHTCORAL]` | #F08080 | `[ORANGE]` | #FFA500 | `[VIOLET]` | #EE82EE |
| `[DARKORCHID]` | #9932CC | `[LIGHTCYAN]` | #E0FFFF | `[ORANGERED]` | #FF4500 | `[WHEAT]` | #F5DEB3 |
| `[DARKRED]` | #8B0000 | `[LIGHTGOLDENRODYELLOW]` | #FAFAD2 | `[ORCHID]` | #DA70D6 | `[WHITE]` | #FFFFFF |
| `[DARKSALMON]` | #E9967A | `[LIGHTGRAY]` | #D3D3D3 | `[PALEGOLDENROD]` | #EEE8AA | `[WHITESMOKE]` | #F5F5F5 |
| `[DARKSEAGREEN]` | #8FBC8B | `[LIGHTGREEN]` | #90EE90 | `[PALEGREEN]` | #98FB98 | `[YELLOW]` | #FFFF00 |
| `[DARKSLATEBLUE]` | #483D8B | `[LIGHTPINK]` | #FFB6C1 | `[PALETURQUOISE]` | #AFEEEE | `[YELLOWGREEN]` | #9ACD32 |

## Build

The source code is in `MessageWindow.cs`. To rebuild the .exe after changing it, run `build.bat`.
It uses the C# compiler included with 64-bit Windows (.NET Framework 4).

To use a different icon, replace `icon.ico` and run `build.bat` again. The icon is built into the .exe, so
the .exe doesn't need `icon.ico` to run. Windows Explorer may keep showing the old icon for a while.

The program has been tested on Linux, both with Mono and with Microsoft's Windows Forms library (.NET 8) under
Wine. A copy built on Windows with `build.bat` also runs on both Windows and Linux.

## Changes

Newest first.

December 24, 2026:

- Fixed the included .exe crashing on Windows. It had been built against Mono's libraries and used methods that
  Windows doesn't have. It is now built against Microsoft's .NET Framework libraries.

December 22, 2026:

- Added an icon for the .exe, the window and the taskbar.
- Fixed the last line of the message ignoring `[CENTER]`, or being centered when it should not be, on Windows.
- Spaces around the value in a tag are now ignored in every tag, as in `[SIZE= 16]`.
- The button text is now bold.
- Added the `[BUTTON=...]` tag for the text on the button.
- Added the `/no-error` option, which exits without a window when the text file is missing or can't be read.
- Fixed two crashes caused by unusual `[SIZE=...]` values: extremely long numbers and non-Latin digits.
- Lines with only tags on them no longer leave blank lines.
- Two `[CENTER]` blocks on one line now show on separate lines.
- If the text file can't be read, a path with square brackets in it is shown correctly.
- With more than one monitor, the window is sized for the monitor it opens on.
- Text in the same color as the background, or too close to it, now switches to black or white so it can be read.
- Added the `[CENTER]` tag, and fixed a crash with some mixes of tags and line breaks when run with Mono.
- The window gets wider when large or long text would otherwise wrap.
- The title bar says "Notification" instead of "Message".
- Added the `[BACKGROUND=...]` tag for the window's background color.
- Listed all the supported colors in this README.
- First version, with color, bold and size tags.

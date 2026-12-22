// Shows the text from message.txt in a window with an OK button.
// Usage: MessageWindow.exe [path-to-text-file]
//
// Tags (upper or lower case):
//   [RED]...[/RED]        any .NET color name: BLUE, GREEN, ORANGE, DARKRED...
//   [BOLD]...[/BOLD]      bold text
//   [SIZE=16]...[/SIZE]   text size in points
//   [CENTER]...[/CENTER]  centers the text, on a line of its own
//   [BACKGROUND=NAVY]     background color of the whole window (no closing tag needed)
// Tags can be nested. A tag that is never closed applies to the end of the text.
// Anything else in square brackets is shown as ordinary text.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: AssemblyTitle("Message Window")]
[assembly: AssemblyVersion("1.0.0.0")]

class TextPiece
{
    public string Text;
    public Color Color; // Color.Empty means the default text color
    public bool Bold;
    public float Size;
    public bool Centered;
}

static class Markup
{
    const float MinSize = 6, MaxSize = 96;

    static readonly Regex TagPattern =
        new Regex(@"\[(/?)([A-Za-z]+)(?:=(\d+(?:\.\d+)?|[A-Za-z]+))?\]");

    // "background" is Color.Empty when the text does not set one. If it is set twice, the last one wins.
    public static List<TextPiece> Parse(string text, float defaultSize, out Color background)
    {
        background = Color.Empty;
        var pieces = new List<TextPiece>();
        var colors = new List<Color>();
        var sizes = new List<float>();
        int boldDepth = 0;
        int centerDepth = 0;
        int position = 0;

        // Adds the text from the current position up to "end" in the current style.
        Action<int> addTextUpTo = end =>
        {
            if (end <= position) return;
            string added = text.Substring(position, end - position);
            bool centered = centerDepth > 0;

            // Centered text can't share a line with other text, so start a new line between them.
            TextPiece last = pieces.Count > 0 ? pieces[pieces.Count - 1] : null;
            if (last != null && last.Centered != centered && !last.Text.EndsWith("\n"))
            {
                added = added.TrimStart(' ', '\t');
                if (added.Length == 0) return;
                if (added[0] != '\n') added = "\n" + added;
            }

            pieces.Add(new TextPiece
            {
                Text = added,
                Color = colors.Count > 0 ? colors[colors.Count - 1] : Color.Empty,
                Size = sizes.Count > 0 ? sizes[sizes.Count - 1] : defaultSize,
                Bold = boldDepth > 0,
                Centered = centered
            });
        };

        foreach (Match tag in TagPattern.Matches(text))
        {
            bool closing = tag.Groups[1].Length > 0;
            string name = tag.Groups[2].Value.ToUpperInvariant();
            string value = tag.Groups[3].Value;
            bool hasValue = value.Length > 0;
            bool hasNumber = hasValue && char.IsDigit(value[0]);
            Color color = Color.Empty;

            bool isBold = name == "BOLD" && !hasValue;
            bool isCenter = name == "CENTER" && !hasValue;
            bool isSize = name == "SIZE" && (closing ? !hasValue : hasNumber);
            bool isBackground = name == "BACKGROUND" &&
                (closing ? !hasValue : TryGetColor(value, out color));
            bool isColor = !hasValue && TryGetColor(name, out color);
            if (!isBold && !isCenter && !isSize && !isBackground && !isColor) continue; // not a tag: leave it in the text

            addTextUpTo(tag.Index);
            position = tag.Index + tag.Length;

            if (isBackground || isCenter)
            {
                // One of these tags on a line of its own should not leave a blank line.
                bool startsLine = tag.Index == 0 || text[tag.Index - 1] == '\n';
                if (startsLine && position < text.Length && text[position] == '\n') position++;
            }

            if (isBackground)
            {
                if (!closing) background = color;
            }
            else if (isCenter)
            {
                centerDepth = closing ? Math.Max(0, centerDepth - 1) : centerDepth + 1;
            }
            else if (isBold)
            {
                boldDepth = closing ? Math.Max(0, boldDepth - 1) : boldDepth + 1;
            }
            else if (isSize)
            {
                if (!closing)
                {
                    float size = float.Parse(value, CultureInfo.InvariantCulture);
                    sizes.Add(Math.Max(MinSize, Math.Min(MaxSize, size)));
                }
                else if (sizes.Count > 0)
                {
                    sizes.RemoveAt(sizes.Count - 1);
                }
            }
            else if (!closing)
            {
                colors.Add(color);
            }
            else
            {
                int index = colors.LastIndexOf(color);
                if (index >= 0) colors.RemoveAt(index);
            }
        }

        addTextUpTo(text.Length);

        // Tags on the last line can leave line breaks at the end, which would show as blank lines.
        while (pieces.Count > 0)
        {
            TextPiece last = pieces[pieces.Count - 1];
            last.Text = last.Text.TrimEnd('\n');
            if (last.Text.Length > 0) break;
            pieces.RemoveAt(pieces.Count - 1);
        }
        return pieces;
    }

    static bool TryGetColor(string name, out Color color)
    {
        color = Color.FromName(name);
        return color.IsKnownColor && !color.IsSystemColor && color.A == 255;
    }
}

// Turns the text pieces into RTF, the format the text box uses for styled text.
static class Rtf
{
    public static string Build(List<TextPiece> pieces, string fontName, Color defaultColor)
    {
        var colors = new List<Color>();
        var body = new StringBuilder();
        var line = new StringBuilder();
        bool centered = false; // alignment applies to a whole line

        foreach (TextPiece piece in pieces)
        {
            Color color = piece.Color.IsEmpty ? defaultColor : piece.Color;
            if (!colors.Contains(color)) colors.Add(color);
            string style = string.Format(CultureInfo.InvariantCulture, @"\cf{0}\fs{1}\b{2} ",
                colors.IndexOf(color) + 1, (int)Math.Round(piece.Size * 2), piece.Bold ? "" : "0");

            string[] parts = piece.Text.Split('\n');
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    line.Append(style).Append(@"\par").Append('\n');
                    AddLine(body, line, centered);
                    centered = false;
                }
                if (parts[i].Length == 0) continue;
                line.Append(style);
                AddEscaped(line, parts[i]);
                centered |= piece.Centered;
            }
        }
        AddLine(body, line, centered);

        var rtf = new StringBuilder(@"{\rtf1\ansi\uc1\deff0{\fonttbl{\f0\fnil " + fontName + @";}}{\colortbl;");
        foreach (Color color in colors)
        {
            rtf.AppendFormat(CultureInfo.InvariantCulture, @"\red{0}\green{1}\blue{2};", color.R, color.G, color.B);
        }
        return rtf.Append("}\n").Append(body).Append("}").ToString();
    }

    static void AddLine(StringBuilder body, StringBuilder line, bool centered)
    {
        if (line.Length == 0) return;
        body.Append(centered ? @"\pard\qc\f0" : @"\pard\f0").Append(line);
        line.Clear();
    }

    static void AddEscaped(StringBuilder rtf, string text)
    {
        foreach (char c in text)
        {
            if (c == '\\' || c == '{' || c == '}') rtf.Append('\\').Append(c);
            else if (c == '\t') rtf.Append(@"\tab ");
            else if (c > 126) rtf.Append(@"\u").Append(((short)c).ToString(CultureInfo.InvariantCulture)).Append('?');
            else if (c >= ' ') rtf.Append(c);
        }
    }
}

static class Contrast
{
    // Contrast runs from 1 (same color) to 21 (black on white). This limit catches BLUE on NAVY (1.9)
    // and YELLOW on white (1.1), and still allows ORANGE on white (2.0) and RED on NAVY (4.0).
    const double LowestReadable = 1.9;

    public static bool IsReadable(Color text, Color background)
    {
        return Ratio(text, background) >= LowestReadable;
    }

    // Uses perceived brightness, since green looks much brighter than blue.
    public static bool IsDark(Color color)
    {
        return color.R * 0.299 + color.G * 0.587 + color.B * 0.114 < 128;
    }

    // The contrast ratio from the web accessibility guidelines (WCAG).
    public static double Ratio(Color a, Color b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    static double Luminance(Color color)
    {
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }

    static double Linear(byte channel)
    {
        double value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}

class MessageForm : Form
{
    const string FontName = "Segoe UI";
    const float DefaultTextSize = 11;
    const int MinWidth = 440, TextMargin = 20, FooterHeight = 52;
    const double MaxScreenShare = 0.8; // the window never takes up more of the screen than this

    readonly string message;
    readonly RichTextBox box = new RichTextBox();
    readonly Panel footer = new Panel();
    readonly Button ok = new Button();
    readonly float scale;

    public MessageForm(string message)
    {
        this.message = message;
        using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;

        Text = "Notification";
        AutoScaleMode = AutoScaleMode.None; // sizes are scaled by Px() instead
        Font = new Font(FontName, 9);
        BackColor = SystemColors.Window;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(Px(MinWidth), Px(200));

        box.ReadOnly = true;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = SystemColors.Window;
        box.ForeColor = SystemColors.WindowText;
        box.Font = new Font(FontName, DefaultTextSize);
        box.ScrollBars = RichTextBoxScrollBars.Vertical;
        box.DetectUrls = false;
        box.TabStop = false;
        box.Cursor = Cursors.Default;
        box.Bounds = new Rectangle(Px(TextMargin), Px(TextMargin), MaxTextWidth(), MaxTextHeight());
        box.Enter += delegate { ok.Focus(); }; // keeps the text cursor hidden

        ok.Text = "OK";
        ok.BackColor = SystemColors.Control; // stays readable on any window background
        ok.UseVisualStyleBackColor = true;
        ok.Size = new Size(Px(88), Px(28));
        ok.Click += delegate { Close(); };

        footer.BackColor = SystemColors.Control;
        footer.Dock = DockStyle.Bottom;
        footer.Height = Px(FooterHeight);
        footer.Controls.Add(ok);

        Controls.Add(box);
        Controls.Add(footer);
        AcceptButton = ok; // Enter
        CancelButton = ok; // Esc
    }

    int Px(int value) { return (int)Math.Round(value * scale); }

    int MaxTextWidth()
    {
        int window = (int)(Screen.PrimaryScreen.WorkingArea.Width * MaxScreenShare);
        return Math.Max(Px(MinWidth), window) - 2 * Px(TextMargin);
    }

    int MaxTextHeight()
    {
        int window = (int)(Screen.PrimaryScreen.WorkingArea.Height * MaxScreenShare);
        return window - 2 * Px(TextMargin) - Px(FooterHeight);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        Color background;
        List<TextPiece> pieces = Markup.Parse(message, DefaultTextSize, out background);
        if (!background.IsEmpty)
        {
            BackColor = box.BackColor = footer.BackColor = background;
            box.ForeColor = Contrast.IsDark(background) ? Color.White : Color.Black;
        }

        // Text too close to the background color would be hard to read, so show it in the default text color.
        foreach (TextPiece piece in pieces)
        {
            if (!piece.Color.IsEmpty && !Contrast.IsReadable(piece.Color, box.BackColor)) piece.Color = Color.Empty;
        }

        box.Rtf = Rtf.Build(pieces, FontName, box.ForeColor);
        box.Select(0, 0);

        int lastLineHeight = box.Font.Height; // tallest text on the last line
        foreach (TextPiece piece in pieces)
        {
            int height;
            using (Font font = new Font(FontName, piece.Size, piece.Bold ? FontStyle.Bold : FontStyle.Regular))
            {
                height = font.Height;
            }
            lastLineHeight = piece.Text.Contains("\n") ? height : Math.Max(lastLineHeight, height);
        }

        FitWidth();
        FitHeight(lastLineHeight);

        ClientSize = new Size(box.Width + 2 * Px(TextMargin), box.Bottom + Px(TextMargin) + footer.Height);
        ok.Location = new Point((footer.Width - ok.Width) / 2, (footer.Height - ok.Height) / 2);
        CenterToScreen();
        ActiveControl = ok;
    }

    // Makes the text area wide enough that lines don't wrap, within the limits.
    // The text area starts out at its largest size, so lines that wrap now can't be avoided.
    void FitWidth()
    {
        int maxWidth = box.Width;
        int fewestLines = CountDisplayedLines();
        int widest = 0;

        int start = 0;
        foreach (string line in box.Text.Split('\n'))
        {
            int end = start + line.Length;
            if (box.GetLineFromCharIndex(start) != box.GetLineFromCharIndex(end))
            {
                return; // this line wraps even at the largest width, so keep that width
            }
            widest = Math.Max(widest,
                box.GetPositionFromCharIndex(end).X - box.GetPositionFromCharIndex(start).X);
            start = end + 1;
        }

        int width = widest + Px(8);
        if (TextHeight(0) > MaxTextHeight()) width += SystemInformation.VerticalScrollBarWidth;
        width = Math.Max(Px(MinWidth - 2 * TextMargin), width);

        box.Width = Math.Min(maxWidth, width);
        while (box.Width < maxWidth && CountDisplayedLines() > fewestLines)
        {
            box.Width = Math.Min(maxWidth, box.Width + Px(8));
        }
    }

    // Makes the text area as tall as the text needs; very long text scrolls.
    void FitHeight(int lastLineHeight)
    {
        box.Height = Math.Min(MaxTextHeight(), TextHeight(lastLineHeight) + Px(8));
    }

    int CountDisplayedLines()
    {
        return box.GetLineFromCharIndex(box.TextLength) + 1;
    }

    int TextHeight(int lastLineHeight)
    {
        int lastCharacter = Math.Max(0, box.TextLength - 1);
        return box.GetPositionFromCharIndex(lastCharacter).Y
            - box.GetPositionFromCharIndex(0).Y + lastLineHeight;
    }
}

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        // Keeps text sharp on high-resolution screens.
        if (Environment.OSVersion.Platform == PlatformID.Win32NT) SetProcessDPIAware();

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string path = args.Length > 0
            ? args[0]
            : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "message.txt");
        Application.Run(new MessageForm(ReadMessage(path)));
    }

    static string ReadMessage(string path)
    {
        try
        {
            string text;
            try
            {
                text = File.ReadAllText(path, new UTF8Encoding(false, true));
            }
            catch (DecoderFallbackException)
            {
                text = File.ReadAllText(path, Encoding.Default); // older ANSI text files
            }
            return text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();
        }
        catch (Exception e)
        {
            if (!(e is IOException || e is UnauthorizedAccessException ||
                  e is ArgumentException || e is NotSupportedException)) throw;
            return "[BOLD]The message file could not be read.[/BOLD]\n" + path;
        }
    }
}

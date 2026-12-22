// Shows the text from message.txt in a window with an OK button.
// Usage: MessageWindow.exe [/no-error] [path-to-text-file]
//   /no-error   exit without showing a window if the text file is missing or can't be read
//
// Tags (upper or lower case):
//   [RED]...[/RED]        any .NET color name: BLUE, GREEN, ORANGE, DARKRED...
//   [BOLD]...[/BOLD]      bold text
//   [SIZE=16]...[/SIZE]   text size in points
//   [CENTER]...[/CENTER]  centers the text, on a line of its own
//   [BACKGROUND=NAVY]     background color of the whole window (no closing tag needed)
//   [BUTTON=Exit]         text on the button instead of OK (no closing tag needed)
// Tags can be nested. A tag that is never closed applies to the end of the text.
// A line with only tags on it takes up no space in the window.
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

[assembly: AssemblyTitle("Notification")]
[assembly: AssemblyVersion("1.0.0.0")]

class Message
{
    public List<TextPiece> Pieces = new List<TextPiece>();
    public Color Background = Color.Empty; // Color.Empty means the default window color
    public string Button = "OK";
}

class TextPiece
{
    public string Text;
    public Color Color; // Color.Empty means the default text color
    public bool Bold;
    public float Size = Markup.DefaultSize;
    public bool Centered;
}

static class Markup
{
    public const float DefaultSize = 11;
    const float MinSize = 6, MaxSize = 96;

    static readonly Regex TagPattern =
        new Regex(@"\[(/?)([A-Za-z]+)(?:=([^\[\]\n]+))?\]");
    static readonly Regex NumberPattern = new Regex(@"^[0-9]+(\.[0-9]+)?$");
    static readonly Regex NamePattern = new Regex("^[A-Za-z]+$");

    enum TagKind { None, Bold, Center, Size, Background, Button, Color }

    // Says which tag this is, or None if it is ordinary text in square brackets.
    static TagKind Identify(Match tag, out bool closing, out Color color)
    {
        closing = tag.Groups[1].Length > 0;
        color = Color.Empty;
        string name = tag.Groups[2].Value.ToUpperInvariant();
        string value = ValueOf(tag);
        bool hasValue = tag.Groups[3].Success;

        if (name == "BOLD" && !hasValue) return TagKind.Bold;
        if (name == "CENTER" && !hasValue) return TagKind.Center;
        if (name == "SIZE" && (closing ? !hasValue : NumberPattern.IsMatch(value))) return TagKind.Size;
        if (name == "BACKGROUND" && (closing ? !hasValue : TryGetColor(value, out color))) return TagKind.Background;
        if (name == "BUTTON" && (closing ? !hasValue : value.Length > 0)) return TagKind.Button;
        if (!hasValue && TryGetColor(name, out color)) return TagKind.Color;
        return TagKind.None;
    }

    // The part after "=", or an empty string.
    static string ValueOf(Match tag)
    {
        return tag.Groups[3].Value.Trim();
    }

    static bool IsTag(Match match)
    {
        bool closing;
        Color color;
        return Identify(match, out closing, out color) != TagKind.None;
    }

    // Joins each line that has only tags on it to the next line, so it doesn't show as a blank line.
    static string RemoveTagOnlyLines(string text)
    {
        var result = new StringBuilder();
        foreach (string line in text.Split('\n'))
        {
            string shown = TagPattern.Replace(line, match => IsTag(match) ? "" : match.Value);
            bool onlyTags = shown.Length < line.Length && shown.Trim().Length == 0;
            if (onlyTags) result.Append(line.Trim());
            else result.Append(line).Append('\n');
        }
        return result.ToString();
    }

    // If the background or the button is set more than once, the last one wins.
    public static Message Parse(string text)
    {
        text = RemoveTagOnlyLines(text);
        var message = new Message();
        var pieces = message.Pieces;
        var colors = new List<Color>();
        var sizes = new List<float>();
        int boldDepth = 0;
        int centerDepth = 0;
        bool centeringChanged = false; // since the last piece of text
        int position = 0;

        // Adds the text from the current position up to "end" in the current style.
        Action<int> addTextUpTo = end =>
        {
            if (end <= position) return;
            string added = text.Substring(position, end - position);

            // Centered text gets lines of its own, so start a new line where centering starts or ends.
            if (centeringChanged && pieces.Count > 0 && !pieces[pieces.Count - 1].Text.EndsWith("\n"))
            {
                added = added.TrimStart(' ', '\t');
                if (added.Length == 0) return;
                if (added[0] != '\n') added = "\n" + added;
            }
            centeringChanged = false;

            pieces.Add(new TextPiece
            {
                Text = added,
                Color = colors.Count > 0 ? colors[colors.Count - 1] : Color.Empty,
                Size = sizes.Count > 0 ? sizes[sizes.Count - 1] : DefaultSize,
                Bold = boldDepth > 0,
                Centered = centerDepth > 0
            });
        };

        foreach (Match tag in TagPattern.Matches(text))
        {
            bool closing;
            Color color;
            TagKind kind = Identify(tag, out closing, out color);
            if (kind == TagKind.None) continue; // leave it in the text

            addTextUpTo(tag.Index);
            position = tag.Index + tag.Length;

            switch (kind)
            {
                case TagKind.Bold:
                    boldDepth = closing ? Math.Max(0, boldDepth - 1) : boldDepth + 1;
                    break;

                case TagKind.Center:
                    bool wasCentered = centerDepth > 0;
                    centerDepth = closing ? Math.Max(0, centerDepth - 1) : centerDepth + 1;
                    if (wasCentered != centerDepth > 0) centeringChanged = true;
                    break;

                case TagKind.Size:
                    if (!closing) sizes.Add(ParseSize(ValueOf(tag)));
                    else if (sizes.Count > 0) sizes.RemoveAt(sizes.Count - 1);
                    break;

                case TagKind.Background:
                    if (!closing) message.Background = color;
                    break;

                case TagKind.Button:
                    if (!closing) message.Button = ValueOf(tag);
                    break;

                case TagKind.Color:
                    int index = colors.LastIndexOf(color);
                    if (!closing) colors.Add(color);
                    else if (index >= 0) colors.RemoveAt(index);
                    break;
            }
        }

        addTextUpTo(text.Length);

        // Line breaks at the end would show as blank lines.
        while (pieces.Count > 0)
        {
            TextPiece last = pieces[pieces.Count - 1];
            last.Text = last.Text.TrimEnd('\n');
            if (last.Text.Length > 0) break;
            pieces.RemoveAt(pieces.Count - 1);
        }
        return message;
    }

    static float ParseSize(string value)
    {
        double size; // a number too large for a double fails to parse or comes out as infinity
        if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out size)) return MaxSize;
        return (float)Math.Max(MinSize, Math.Min(MaxSize, size));
    }

    static bool TryGetColor(string name, out Color color)
    {
        color = NamePattern.IsMatch(name) ? Color.FromName(name) : Color.Empty;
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
    // Contrast runs from 1 (same color) to 21 (black on white). This limit catches BLUE on NAVY (1.86)
    // and YELLOW on white (1.07), and still allows ORANGE on white (1.97) and RED on NAVY (4.00).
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
    const int MinWidth = 440, TextMargin = 20, FooterHeight = 52;
    const double MaxScreenShare = 0.8; // the window never takes up more of the screen than this

    readonly Message message;
    readonly RichTextBox box = new RichTextBox();
    readonly Panel footer = new Panel();
    readonly Button ok = new Button();
    readonly float scale;
    readonly Rectangle screen; // the part of the screen that is free for windows

    public MessageForm(Message message)
    {
        this.message = message;
        using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
        screen = Screen.FromPoint(MousePosition).WorkingArea; // the monitor in use

        Text = "Notification";
        SetIcon();
        AutoScaleMode = AutoScaleMode.None; // sizes are scaled by Px() instead
        Font = new Font(FontName, 9);
        BackColor = SystemColors.Window;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(Px(MinWidth), Px(200));

        box.ReadOnly = true;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = SystemColors.Window;
        box.ForeColor = SystemColors.WindowText;
        box.Font = new Font(FontName, Markup.DefaultSize);
        box.ScrollBars = RichTextBoxScrollBars.Vertical;
        box.DetectUrls = false;
        box.TabStop = false;
        box.Cursor = Cursors.Default;
        box.Bounds = new Rectangle(Px(TextMargin), Px(TextMargin), MaxTextWidth(), MaxTextHeight());
        box.Enter += delegate { ok.Focus(); }; // keeps the text cursor hidden

        ok.Text = message.Button;
        ok.Font = new Font(Font, FontStyle.Bold);
        ok.UseMnemonic = false; // show "&" as written
        ok.AutoEllipsis = true; // for text too long for the screen
        ok.BackColor = SystemColors.Control; // stays readable on any window background
        ok.UseVisualStyleBackColor = true;
        int buttonWidth = TextRenderer.MeasureText(ok.Text, ok.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + Px(24);
        ok.Size = new Size(Math.Min(MaxTextWidth(), Math.Max(Px(88), buttonWidth)), Px(28));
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

    // Uses icon.ico for the window and the taskbar. build.bat also puts it on the .exe file.
    void SetIcon()
    {
        try
        {
            using (Stream icon = typeof(MessageForm).Assembly.GetManifestResourceStream("icon.ico"))
            {
                if (icon != null) Icon = new Icon(icon);
            }
        }
        catch (Exception)
        {
            // Keep the default icon: an icon that can't be used must not stop the message from showing.
        }
    }

    int Px(int value) { return (int)Math.Round(value * scale); }

    int MaxTextWidth()
    {
        int window = (int)(screen.Width * MaxScreenShare);
        return Math.Max(Px(MinWidth), window) - 2 * Px(TextMargin);
    }

    int MaxTextHeight()
    {
        int window = (int)(screen.Height * MaxScreenShare);
        return window - 2 * Px(TextMargin) - Px(FooterHeight);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        List<TextPiece> pieces = message.Pieces;
        Color background = message.Background;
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

        // The Windows text box ignores the RTF alignment of the last line, so set it here.
        // Mono gets it right already, and its text box can crash on this.
        if (Program.OnWindows)
        {
            bool lastCentered = pieces.Count > 0 && pieces[pieces.Count - 1].Centered;
            box.Select(box.TextLength, 0);
            box.SelectionAlignment = lastCentered ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        }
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
        box.Width = Math.Max(box.Width, ok.Width); // leaves room for a wide button
        FitHeight(lastLineHeight);

        ClientSize = new Size(box.Width + 2 * Px(TextMargin), box.Bottom + Px(TextMargin) + footer.Height);
        ok.Location = new Point((footer.Width - ok.Width) / 2, (footer.Height - ok.Height) / 2);
        Location = new Point(screen.X + (screen.Width - Width) / 2, screen.Y + (screen.Height - Height) / 2);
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
    public static readonly bool OnWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        // Keeps text sharp on high-resolution screens.
        if (OnWindows) SetProcessDPIAware();

        bool noError = false;
        string path = null;
        foreach (string arg in args)
        {
            if (arg.Equals("/no-error", StringComparison.OrdinalIgnoreCase)) noError = true;
            else if (path == null) path = arg;
        }
        if (path == null) path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "message.txt");

        Message message = ReadMessage(path, noError);
        if (message == null) return;

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MessageForm(message));
    }

    // If the file can't be read, returns an error message to show, or null if noError is set.
    static Message ReadMessage(string path, bool noError)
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
            return Markup.Parse(text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd());
        }
        catch (Exception e)
        {
            if (!(e is IOException || e is UnauthorizedAccessException ||
                  e is ArgumentException || e is NotSupportedException)) throw;
            if (noError) return null;

            // Built directly, because brackets in the path must not be read as tags.
            var message = new Message();
            message.Pieces.Add(new TextPiece { Text = "The message file could not be read.", Bold = true });
            message.Pieces.Add(new TextPiece { Text = "\n" + path });
            return message;
        }
    }
}

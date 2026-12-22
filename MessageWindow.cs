// Shows the text from message.txt in a window with an OK button.
// Usage: MessageWindow.exe [path-to-text-file]
//
// Tags (upper or lower case):
//   [RED]...[/RED]        any .NET color name: BLUE, GREEN, ORANGE, DARKRED...
//   [BOLD]...[/BOLD]      bold text
//   [SIZE=16]...[/SIZE]   text size in points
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
        int position = 0;

        // Adds the text from the current position up to "end" in the current style.
        Action<int> addTextUpTo = end =>
        {
            if (end <= position) return;
            pieces.Add(new TextPiece
            {
                Text = text.Substring(position, end - position),
                Color = colors.Count > 0 ? colors[colors.Count - 1] : Color.Empty,
                Size = sizes.Count > 0 ? sizes[sizes.Count - 1] : defaultSize,
                Bold = boldDepth > 0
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
            bool isSize = name == "SIZE" && (closing ? !hasValue : hasNumber);
            bool isBackground = name == "BACKGROUND" &&
                (closing ? !hasValue : TryGetColor(value, out color));
            bool isColor = !hasValue && TryGetColor(name, out color);
            if (!isBold && !isSize && !isBackground && !isColor) continue; // not a tag: leave it in the text

            addTextUpTo(tag.Index);
            position = tag.Index + tag.Length;

            if (isBackground)
            {
                if (!closing) background = color;

                // A background tag on a line of its own should not leave a blank line.
                bool startsLine = tag.Index == 0 || text[tag.Index - 1] == '\n';
                if (startsLine && position < text.Length && text[position] == '\n') position++;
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
        return pieces;
    }

    static bool TryGetColor(string name, out Color color)
    {
        color = Color.FromName(name);
        return color.IsKnownColor && !color.IsSystemColor && color.A == 255;
    }
}

class MessageForm : Form
{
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
        Font = new Font("Segoe UI", 9);
        BackColor = SystemColors.Window;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(Px(MinWidth), Px(200));

        box.ReadOnly = true;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = SystemColors.Window;
        box.ForeColor = SystemColors.WindowText;
        box.Font = new Font("Segoe UI", DefaultTextSize);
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
            box.ForeColor = IsDark(background) ? Color.White : Color.Black;
        }

        box.Text = string.Concat(pieces.ConvertAll(piece => piece.Text));

        int start = 0;
        int lastLineHeight = box.Font.Height; // tallest text on the last line
        foreach (TextPiece piece in pieces)
        {
            var font = new Font("Segoe UI", piece.Size, piece.Bold ? FontStyle.Bold : FontStyle.Regular);
            box.Select(start, piece.Text.Length);
            box.SelectionColor = piece.Color.IsEmpty ? box.ForeColor : piece.Color;
            box.SelectionFont = font;
            start += piece.Text.Length;

            lastLineHeight = piece.Text.Contains("\n")
                ? font.Height
                : Math.Max(lastLineHeight, font.Height);
        }

        box.Select(0, 0);
        box.ScrollToCaret();
        FitWidth();
        FitHeight(lastLineHeight);

        ClientSize = new Size(box.Width + 2 * Px(TextMargin), box.Bottom + Px(TextMargin) + footer.Height);
        ok.Location = new Point((footer.Width - ok.Width) / 2, (footer.Height - ok.Height) / 2);
        CenterToScreen();
        ActiveControl = ok;
    }

    // Uses perceived brightness, since green looks much brighter than blue.
    static bool IsDark(Color color)
    {
        return color.R * 0.299 + color.G * 0.587 + color.B * 0.114 < 128;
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
            widest = Math.Max(widest, box.GetPositionFromCharIndex(end).X);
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
            return text.Replace("\r\n", "\n").TrimEnd();
        }
        catch (Exception e)
        {
            if (!(e is IOException || e is UnauthorizedAccessException ||
                  e is ArgumentException || e is NotSupportedException)) throw;
            return "[BOLD]The message file could not be read.[/BOLD]\n" + path;
        }
    }
}

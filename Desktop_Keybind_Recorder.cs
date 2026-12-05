using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal sealed class Shortcut
{
    public readonly Keys Key;
    public readonly Keys Modifiers;
    // "Reserved" now means a plain key (no Ctrl/Alt). It is watched, never blocked from other apps.
    public readonly bool Reserved;
    private bool wasDown;

    public Shortcut(Keys key, Keys modifiers, bool reserved = false)
    {
        Key = key;
        Modifiers = modifiers;
        if (reserved ? !CanReserve(key, modifiers) : !Supports(key, modifiers))
            throw new ArgumentException("Choose a supported shortcut.");
        Reserved = reserved;
    }

    public static bool Supports(Keys key, Keys modifiers)
    {
        if ((modifiers & ~(Keys.Control | Keys.Shift | Keys.Alt)) != 0) return false;
        if (key == Keys.None || IsModifierKey(key)) return false;
        bool navigation = key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down
            || key == Keys.Home || key == Keys.End || key == Keys.PageUp || key == Keys.PageDown
            || key == Keys.Insert || key == Keys.Delete || key == Keys.Escape || key == Keys.Tab;
        return (modifiers & (Keys.Control | Keys.Alt)) != 0 || navigation || (key >= Keys.F1 && key <= Keys.F24);
    }

    public static bool IsModifierKey(Keys key)
    {
        return key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin
            || (key >= Keys.LShiftKey && key <= Keys.RMenu);
    }
    public static bool CanReserve(Keys key, Keys modifiers)
    {
        if (modifiers == Keys.None)
        {
            return (key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9)
                || (key >= Keys.NumPad0 && key <= Keys.NumPad9) || IsQwertySymbol(key)
                || key == Keys.Add || key == Keys.Subtract || key == Keys.Multiply
                || key == Keys.Divide || key == Keys.Decimal || key == Keys.Space;
        }
        return modifiers == Keys.Shift && ((key >= Keys.D0 && key <= Keys.D9) || IsQwertySymbol(key));
    }
    public static bool IsQwertySymbol(Keys key)
    {
        return key == Keys.Oemtilde || key == Keys.OemMinus || key == Keys.Oemplus
            || key == Keys.OemOpenBrackets || key == Keys.OemCloseBrackets || key == Keys.OemPipe
            || key == Keys.OemSemicolon || key == Keys.OemQuotes
            || key == Keys.Oemcomma || key == Keys.OemPeriod || key == Keys.OemQuestion;
    }
    public string ListLabel { get { return ToString() + (Reserved ? "   (plain key)" : ""); } }

    public bool Sample(Keys modifiers, Func<Keys, bool> isDown)
    {
        // Only query a chosen base key when its exact modifiers are held,
        // except plain A-Z keys so typing uppercase letters with Shift still matches.
        bool matchModifiers = modifiers == Modifiers
            || (Reserved && Modifiers == Keys.None && Key >= Keys.A && Key <= Keys.Z && modifiers == Keys.Shift);
        bool down = matchModifiers && isDown(Key);
        bool pressed = down && !wasDown;
        wasDown = down;
        return pressed;
    }

    public override string ToString()
    {
        return FormatKey(Key, Modifiers);
    }

    public static string FormatKey(Keys key, Keys modifiers)
    {
        if (modifiers == Keys.Shift)
        {
            string shifted = ShiftedSymbol(key);
            if (shifted != null) return shifted;
        }
        string prefix = (modifiers.HasFlag(Keys.Control) ? "Ctrl + " : "")
            + (modifiers.HasFlag(Keys.Alt) ? "Alt + " : "") + (modifiers.HasFlag(Keys.Shift) ? "Shift + " : "");
        if (key >= Keys.D0 && key <= Keys.D9) return prefix + ((int)key - (int)Keys.D0);
        string plain = UnshiftedSymbol(key);
        if (plain != null) return prefix + plain;
        return prefix + key;
    }

    private static string UnshiftedSymbol(Keys key)
    {
        switch (key)
        {
            case Keys.Oemtilde: return "`";
            case Keys.OemMinus: return "-";
            case Keys.Oemplus: return "=";
            case Keys.OemOpenBrackets: return "[";
            case Keys.OemCloseBrackets: return "]";
            case Keys.OemPipe: return "\\";
            case Keys.OemSemicolon: return ";";
            case Keys.OemQuotes: return "'";
            case Keys.Oemcomma: return ",";
            case Keys.OemPeriod: return ".";
            case Keys.OemQuestion: return "/";
            default: return null;
        }
    }

    private static string ShiftedSymbol(Keys key)
    {
        switch (key)
        {
            case Keys.D1: return "!";
            case Keys.D2: return "@";
            case Keys.D3: return "#";
            case Keys.D4: return "$";
            case Keys.D5: return "%";
            case Keys.D6: return "^";
            case Keys.D7: return "&";
            case Keys.D8: return "*";
            case Keys.D9: return "(";
            case Keys.D0: return ")";
            case Keys.Oemtilde: return "~";
            case Keys.OemMinus: return "_";
            case Keys.Oemplus: return "+";
            case Keys.OemOpenBrackets: return "{";
            case Keys.OemCloseBrackets: return "}";
            case Keys.OemPipe: return "|";
            case Keys.OemSemicolon: return ":";
            case Keys.OemQuotes: return "\"";
            case Keys.Oemcomma: return "<";
            case Keys.OemPeriod: return ">";
            case Keys.OemQuestion: return "?";
            default: return null;
        }
    }
}

// Receives only messages addressed to this focused control.
internal sealed class KeySurface : Button
{
    public Action<Keys> Pressed;
    [DllImport("user32.dll")]
    private static extern short GetKeyState(int virtualKey);

    public override bool PreProcessMessage(ref Message msg)
    {
        const int keyDown = 0x100, sysDown = 0x104, keyUp = 0x101, sysUp = 0x105;
        if (msg.Msg != keyDown && msg.Msg != sysDown && msg.Msg != keyUp && msg.Msg != sysUp)
            return base.PreProcessMessage(ref msg);
        Keys key = (Keys)msg.WParam.ToInt32();
        if (msg.Msg == keyUp || msg.Msg == sysUp || (msg.LParam.ToInt64() & (1L << 30)) != 0)
            return true;
        if (GetKeyState((int)Keys.LWin) < 0 || GetKeyState((int)Keys.RWin) < 0 || Shortcut.IsModifierKey(key))
            return true;
        if (Pressed != null) Pressed(key | ModifierKeys);
        return true;
    }
}

internal sealed class BindingPicker : Form
{
    public Shortcut Selection;
    public BindingPicker()
    {
        Text = "Add a key or shortcut";
        Font = new Font("Segoe UI", 10);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(490, 225);
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14) };
        Controls.Add(layout);
        layout.Controls.Add(new Label { AutoSize = true, Text = "Press the shortcut you want to record across apps." });
        var surface = new KeySurface { Text = "Listening for a key...", Size = new Size(398, 44), AccessibleName = "Press a key or shortcut", UseMnemonic = false };
        const string hint = "Use Ctrl or Alt with a key, or choose a function or navigation key.";
        var scope = new Label { AutoSize = true, MaximumSize = new Size(450, 0), Text = hint };
        var reserve = new CheckBox { Text = "Record this key on its own (it still types normally)", AutoSize = true, Visible = false };
        var accept = new Button { AutoSize = true, Text = "Add key", Enabled = false, DialogResult = DialogResult.OK };
        var cancel = new Button { AutoSize = true, Text = "Cancel", DialogResult = DialogResult.Cancel };
        var actions = new FlowLayoutPanel { AutoSize = true };
        actions.Controls.AddRange(new Control[] { accept, cancel });
        layout.Controls.AddRange(new Control[] { surface, reserve, scope, actions });
        CancelButton = cancel;
        Keys candidate = Keys.None;
        reserve.CheckedChanged += delegate {
            Selection = reserve.Checked ? new Shortcut(candidate & Keys.KeyCode, candidate & Keys.Modifiers, true) : null;
            accept.Enabled = Selection != null;
        };
        surface.Pressed = delegate(Keys data) {
            candidate = data;
            Keys key = data & Keys.KeyCode, mods = data & Keys.Modifiers;
            reserve.Checked = false;
            reserve.Visible = Shortcut.CanReserve(key, mods);
            Selection = Shortcut.Supports(key, mods) ? new Shortcut(key, mods) : null;
            accept.Enabled = Selection != null;
            surface.Text = Selection != null ? Selection.ToString()
                : reserve.Visible ? Shortcut.FormatKey(key, mods) : new KeysConverter().ConvertToString(data);
            scope.Text = Selection != null ? "Records across apps while the shortcut keeps its usual action."
                : reserve.Visible ? "Records this key while you type normally. Other apps still receive it." : hint;
            if (accept.Enabled) accept.Focus();
            else if (reserve.Visible) reserve.Focus();
        };
        Shown += delegate { surface.Focus(); };
    }
}

internal sealed class Recorder : Form
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);
    private static bool IsDown(Keys key) { return GetAsyncKeyState((int)key) < 0; }
    private readonly Func<Keys, bool> isDown;
    private readonly Timer timer = new Timer { Interval = 15 };
    private readonly ListBox chosen = new ListBox();
    private readonly ListView recent = new ListView();
    private readonly Label status = new Label();
    private readonly Label destination = new Label();
    private readonly Button toggle = MakeButton("Start recording");
    private readonly Button remove = MakeButton("Remove selected");
    private readonly Button add = MakeButton("Add a key or shortcut...");
    private StreamWriter writer;
    private long saved;

    public Recorder() : this(IsDown) { }
    internal Recorder(Func<Keys, bool> keyState)
    {
        isDown = keyState;
        Text = "Desktop Keybind Recorder";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(840, 550);
        MinimumSize = new Size(760, 510);
        BackColor = Color.FromArgb(246, 248, 245);

        TableLayoutPanel shell = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 4 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(shell);
        Label intro = new Label { AutoSize = true, Text = "Record selected shortcuts while you work in other apps.", Margin = new Padding(2, 2, 0, 14) };
        shell.Controls.Add(intro, 0, 0);

        TableLayoutPanel columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        shell.Controls.Add(columns, 0, 1);
        TableLayoutPanel left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(0, 0, 10, 0) };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        columns.Controls.Add(left, 0, 0);
        left.Controls.Add(Heading("Keys to record"), 0, 0);
        left.Controls.Add(add, 0, 1);
        chosen.Dock = DockStyle.Fill;
        chosen.AccessibleName = "Keys to record";
        chosen.DisplayMember = "ListLabel";
        chosen.HorizontalScrollbar = true;
        left.Controls.Add(chosen, 0, 2);
        left.Controls.Add(remove, 0, 3);

        TableLayoutPanel right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        columns.Controls.Add(right, 1, 0);
        right.Controls.Add(Heading("Recent activity"), 0, 0);
        recent.Dock = DockStyle.Fill;
        recent.View = View.Details;
        recent.FullRowSelect = true;
        recent.AccessibleName = "Recent activity, newest first";
        recent.Columns.Add("Local date", 100);
        recent.Columns.Add("Local time", 116);
        recent.Columns.Add("Shortcut", 160);
        right.Controls.Add(recent, 0, 1);

        FlowLayoutPanel actions = Flow();
        actions.Margin = new Padding(0, 12, 0, 4);
        status.AutoSize = true;
        status.Margin = new Padding(10, 9, 0, 0);
        status.Text = "Ready";
        actions.Controls.AddRange(new Control[] { toggle, status });
        shell.Controls.Add(actions, 0, 2);
        destination.Dock = DockStyle.Fill;
        destination.AutoSize = true;
        destination.Text = "Choose a CSV file when you start. Each match is saved immediately.";
        shell.Controls.Add(destination, 0, 3);

        foreach (Keys value in new Keys[] { Keys.C, Keys.V, Keys.S, Keys.Z })
            chosen.Items.Add(new Shortcut(value, Keys.Control));
        for (Keys key = Keys.A; key <= Keys.Z; key++)
            chosen.Items.Add(new Shortcut(key, Keys.None, true));
        for (Keys key = Keys.D0; key <= Keys.D9; key++)
            chosen.Items.Add(new Shortcut(key, Keys.None, true));
        Keys[] qwertySymbols = new Keys[] {
            Keys.Oemtilde, Keys.OemMinus, Keys.Oemplus, Keys.OemOpenBrackets, Keys.OemCloseBrackets,
            Keys.OemPipe, Keys.OemSemicolon, Keys.OemQuotes, Keys.Oemcomma, Keys.OemPeriod, Keys.OemQuestion
        };
        foreach (Keys key in qwertySymbols)
            chosen.Items.Add(new Shortcut(key, Keys.None, true));
        foreach (Keys key in new Keys[] { Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9, Keys.D0 })
            chosen.Items.Add(new Shortcut(key, Keys.Shift, true));
        foreach (Keys key in qwertySymbols)
            chosen.Items.Add(new Shortcut(key, Keys.Shift, true));
        chosen.SelectedIndex = 0;
        add.Click += delegate {
            bool resume = timer.Enabled;
            if (resume) Pause();
            using (var picker = new BindingPicker())
                if (picker.ShowDialog(this) == DialogResult.OK) AddSelected(picker.Selection);
            if (resume) Resume();
        };
        remove.Click += delegate {
            if (chosen.SelectedIndex >= 0) chosen.Items.RemoveAt(chosen.SelectedIndex);
            RefreshControls();
        };
        chosen.SelectedIndexChanged += delegate { RefreshControls(); };
        toggle.Click += delegate {
            if (timer.Enabled) Pause();
            else if (writer != null) Resume();
            else ChooseFile();
        };
        timer.Tick += delegate { Sample(true); };
    }

    private static Label Heading(string text)
    {
        return new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold), Margin = new Padding(2, 0, 0, 8) };
    }
    private static Button MakeButton(string text)
    {
        return new Button { Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(5, 1, 5, 1), UseVisualStyleBackColor = true };
    }
    private static FlowLayoutPanel Flow()
    {
        return new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
    }
    private void AddSelected(Shortcut binding)
    {
        for (int i = 0; i < chosen.Items.Count; i++)
        {
            Shortcut item = (Shortcut)chosen.Items[i];
            if (item.Key != binding.Key || item.Modifiers != binding.Modifiers) continue;
            chosen.Items[i] = binding;
            chosen.SelectedIndex = i;
            RefreshControls();
            return;
        }
        chosen.SelectedIndex = chosen.Items.Add(binding);
        RefreshControls();
    }
    private void ChooseFile()
    {
        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Title = "Create a shortcut log";
            dialog.Filter = "CSV file (*.csv)|*.csv";
            dialog.FileName = "keybinds-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".csv";
            dialog.DefaultExt = "csv";
            dialog.OverwritePrompt = false;
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                // Creating a new log never truncates a previous session.
                writer = new StreamWriter(new FileStream(dialog.FileName, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(true));
                writer.AutoFlush = true;
                writer.WriteLine("Shortcut,Local date,Local time,UTC timestamp");
                destination.Text = "Saving to " + dialog.FileName;
                recent.Items.Clear();
                saved = 0;
                Resume();
            }
            catch (IOException ex) { ShowFileError(ex); }
            catch (UnauthorizedAccessException ex) { ShowFileError(ex); }
        }
    }
    private void Resume()
    {
        // Prime key state so a key already held down is not logged as a new press.
        Sample(false);
        timer.Start();
        RefreshControls();
    }
    private void Pause()
    {
        timer.Stop();
        RefreshControls();
    }
    private void RefreshControls()
    {
        bool active = timer.Enabled;
        chosen.Enabled = !active;
        remove.Enabled = !active && chosen.SelectedIndex >= 0;
        toggle.Enabled = active || chosen.Items.Count > 0;
        toggle.Text = active ? "Pause recording" : writer == null ? "Start recording" : "Resume recording";
        string state = active ? "Recording" : writer == null ? "Ready" : "Paused";
        status.Text = state + "   |   " + saved + " saved";
        Text = state + " - Desktop Keybind Recorder";
    }
    private void Sample(bool log)
    {
        Keys modifiers = Keys.None;
        if (isDown(Keys.ControlKey)) modifiers |= Keys.Control;
        if (isDown(Keys.ShiftKey)) modifiers |= Keys.Shift;
        if (isDown(Keys.Menu)) modifiers |= Keys.Alt;
        // Win-key combinations are outside the picker. Ignore them even when Alt is also held.
        if (isDown(Keys.LWin) || isDown(Keys.RWin)) modifiers = Keys.Modifiers;
        foreach (Shortcut shortcut in chosen.Items)
        {
            if (!shortcut.Sample(modifiers, isDown) || !log) continue;
            SaveMatch(shortcut);
            if (writer == null) return;
        }
    }
    private void SaveMatch(Shortcut shortcut)
    {
        DateTimeOffset now = DateTimeOffset.Now;
        string date = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string time = now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        try { writer.WriteLine("{0},{1},{2},{3}", CsvField(shortcut.ToString()), date, time, now.UtcDateTime.ToString("o", CultureInfo.InvariantCulture)); }
        catch (IOException ex) { ShowFileError(ex); return; }
        catch (UnauthorizedAccessException ex) { ShowFileError(ex); return; }
        saved++;
        recent.Items.Insert(0, new ListViewItem(new string[] { date, time, shortcut.ToString() }));
        if (recent.Items.Count > 150) recent.Items.RemoveAt(recent.Items.Count - 1);
        status.Text = "Recording   |   " + saved + " saved";
    }
    private static string CsvField(string value)
    {
        if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
    private void ShowFileError(Exception ex)
    {
        timer.Stop();
        CloseLog();
        RefreshControls();
        destination.Text = "Recording stopped. Start again and choose a new writable file.";
        MessageBox.Show(this, ex.Message, "Could not save the log", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
    private void CloseLog()
    {
        if (writer == null) return;
        try { writer.Dispose(); }
        catch (IOException) { /* A failed write has already stopped capture. */ }
        finally { writer = null; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { timer.Dispose(); CloseLog(); }
        base.Dispose(disposing);
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Recorder());
    }
}

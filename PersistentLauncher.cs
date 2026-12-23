using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

/// <summary>
/// Discord Quest Completer - Auto-completes Discord Quests by spoofing game executables.
/// Clones itself into a fake_games directory structure and launches as a ghost window
/// with the game title so Discord's passive process scanner registers playtime.
/// </summary>
public static class ColorLerp {
    public static Color Lerp(Color a, Color b, float t) {
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t + 0.5f),
            (int)(a.R + (b.R - a.R) * t + 0.5f),
            (int)(a.G + (b.G - a.G) * t + 0.5f),
            (int)(a.B + (b.B - a.B) * t + 0.5f));
    }
}

/// <summary> Per-game settings. Public fields so JavaScriptSerializer round-trips them. </summary>
public class GameEntry {
    public string Exe;
    public int TargetMinutes; // 0 = no time limit
}
public class IconButton : Button {
    private string _glyph;
    public string Glyph {
        get { return _glyph; }
        set { _glyph = value; }
    }
    public Color IconColor = Color.White;

    public IconButton(string glyph) {
        _glyph = glyph;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        ForeColor = Color.White;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = ClientRectangle;
        int cx = rect.Width / 2;
        int cy = rect.Height / 2;
        int s = Math.Min(rect.Width, rect.Height) / 3;
        Color c = Enabled ? IconColor : Color.Gray;
        using (var pen = new Pen(c, 2.5f)) {
            pen.StartCap = pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
            if (Glyph == "play") {
                float p = s * 1.1f;
                g.FillPolygon(new SolidBrush(c), new PointF[] {
                    new PointF(cx - p * 0.55f, cy - p * 0.6f),
                    new PointF(cx + p * 0.75f, cy),
                    new PointF(cx - p * 0.55f, cy + p * 0.6f)
                });
            }
            else if (Glyph == "stop") {
                g.FillRectangle(new SolidBrush(c), cx - s * 0.8f, cy - s * 0.8f, s * 1.6f, s * 1.6f);
            }
            else if (Glyph == "trash") {
                float w = s * 1.1f;
                // handle + lid
                g.DrawLine(pen, cx, cy - w, cx, cy - w * 0.72f);
                g.DrawLine(pen, cx - w * 0.85f, cy - w * 0.72f, cx + w * 0.85f, cy - w * 0.72f);
                // body
                g.DrawLine(pen, cx - w * 0.62f, cy - w * 0.72f, cx - w * 0.5f, cy + w * 0.95f);
                g.DrawLine(pen, cx + w * 0.62f, cy - w * 0.72f, cx + w * 0.5f, cy + w * 0.95f);
                g.DrawLine(pen, cx - w * 0.5f, cy + w * 0.95f, cx + w * 0.5f, cy + w * 0.95f);
                // ribs
                g.DrawLine(pen, cx - w * 0.22f, cy - w * 0.35f, cx - w * 0.18f, cy + w * 0.55f);
                g.DrawLine(pen, cx + w * 0.22f, cy - w * 0.35f, cx + w * 0.18f, cy + w * 0.55f);
            }
            else if (Glyph == "moon") {
                float rad = s * 0.9f;
                g.DrawArc(pen, cx - rad, cy - rad, rad * 2, rad * 2, 40, 280);
                g.DrawArc(pen, cx - rad * 0.2f, cy - rad * 0.6f, rad * 1.3f, rad * 1.3f, 140, 260);
            }
            else if (Glyph == "sun") {
                float rad = s * 0.5f;
                g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
                for (int i = 0; i < 8; i++) {
                    double ang = i * Math.PI / 4.0;
                    g.DrawLine(pen,
                        (float)(cx + Math.Cos(ang) * s * 0.72), (float)(cy + Math.Sin(ang) * s * 0.72),
                        (float)(cx + Math.Cos(ang) * s * 1.0), (float)(cy + Math.Sin(ang) * s * 1.0));
                }
            }
            else if (Glyph == "plus") {
                g.DrawLine(pen, cx - s * 0.8f, cy, cx + s * 0.8f, cy);
                g.DrawLine(pen, cx, cy - s * 0.8f, cx, cy + s * 0.8f);
            }
            else if (Glyph == "github") {
                // GitHub octocat-like icon (simplified)
                float rad = s * 0.75f;
                g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
                // ears
                g.DrawLine(pen, cx - rad * 0.7f, cy - rad * 0.5f, cx - rad * 1.1f, cy - rad * 0.9f);
                g.DrawLine(pen, cx + rad * 0.7f, cy - rad * 0.5f, cx + rad * 1.1f, cy - rad * 0.9f);
                // eyes
                g.FillEllipse(new SolidBrush(c), cx - rad * 0.3f, cy - rad * 0.1f, rad * 0.25f, rad * 0.25f);
                g.FillEllipse(new SolidBrush(c), cx + rad * 0.1f, cy - rad * 0.1f, rad * 0.25f, rad * 0.25f);
            }
        }
    }
}

/// <summary>
/// Owner-drawn ListBox with a green flash + slide-in animation when a new item is added.
/// </summary>
public class GameListBox : ListBox {
    private System.Windows.Forms.Timer flashTimer;
    private int flashIndex = -1;
    private int flashStep;
    private const int FlashSteps = 28; // ~450ms at 16ms tick
    private int rowHeight = 21;   // row height set to fit the control font
    private int textHeight = 13;  // measured text height, for precise vertical centering
    private static readonly int PadX = 4; // horizontal breathing room so text doesn't hug the edges

    public GameListBox() {
        // Plain owner-draw: adding ControlStyles.UserPaint to a ListBox breaks its
        // internal item-paint scheduling and made items only draw on click.
        DrawMode = DrawMode.OwnerDrawFixed;
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        // The form scales its font up by +2pt (and on a hi-DPI monitor the text is
        // physically larger still), so the default ~21px row is too short and the
        // names of adjacent rows overlap. Size each row to the actual font and
        // center the text with TextRenderer instead of the native item layout.
        int h = TextRenderer.MeasureText("AAAAAAAAAA", this.Font).Height; // 10 chars -> at least one line
        rowHeight = Math.Max(this.Font.Height + 8, h + 6);
        textHeight = h;
        ItemHeight = rowHeight; // empty at construction, safe to set here
    }

    // ItemHeight can only be set while the list is empty.
    public void RefreshRowHeight() {
        if (Items.Count > 0) return;
        ItemHeight = rowHeight;
    }

    // If the form's font changes later, the rows must follow it.
    protected override void OnFontChanged(EventArgs e) {
        base.OnFontChanged(e);
        int h = TextRenderer.MeasureText("AAAAAAAAAA", this.Font).Height;
        rowHeight = Math.Max(this.Font.Height + 8, h + 6);
        textHeight = h;
        RefreshRowHeight();
    }

    /// <summary> Forces a full repaint of all visible list items (not just the control frame). </summary>
    public void RepaintItems() {
        // No-arg Invalidate() marks the client area and triggers WM_DRAWITEM for every
        // visible item. Invalidate(true) only repaints the frame, leaving items blank
        // until clicked (the native ListBox caches its item drawings).
        Invalidate();
    }

    /// <summary> Selects and animates the named item (green flash + slight slide into place). </summary>
    public void StartAddAnimation(string name) {
        if (string.IsNullOrEmpty(name)) return;
        flashIndex = -1;
        for (int k = 0; k < Items.Count; k++) {
            if (Items[k].ToString() == name) { flashIndex = k; break; }
        }
        if (flashIndex < 0) return;
        SelectedIndex = flashIndex;
        TopIndex = Math.Max(0, flashIndex - 1); // scrolls the new item into view
        if (flashTimer != null) { flashTimer.Stop(); flashTimer.Dispose(); flashTimer = null; }
        flashStep = 0;
        flashTimer = new System.Windows.Forms.Timer { Interval = 16 };
        flashTimer.Tick += (s, ev) => {
            flashStep++;
            if (flashStep >= FlashSteps || flashIndex < 0 || flashIndex >= Items.Count) {
                flashIndex = -1;
                flashStep = 0;
                flashTimer.Stop();
                flashTimer.Dispose();
                flashTimer = null;
                RepaintItems();
                return;
            }
            RepaintItems();
        };
        flashTimer.Start();
        RepaintItems();
    }

    // Force full-item repaint when the selection changes
    protected override void OnSelectedIndexChanged(System.EventArgs e) { base.OnSelectedIndexChanged(e); RepaintItems(); }

    protected override void OnDrawItem(DrawItemEventArgs e) {
        int i = e.Index;
        if (i < 0 || i >= Items.Count) return;
        bool flashing = (i == flashIndex && flashStep > 0);
        float t = flashing ? (float)flashStep / FlashSteps : 0f;
        float eased = 1f - (1f - t) * (1f - t); // easeOutQuad

        // Slide: item starts a few px below and settles into place
        int off = flashing ? (int)(6f * (1f - eased) + 0.5f) : 0;
        // Keep the slid row inside its own band: the row above stays untouched
        int maxOff = Math.Max(0, rowHeight - e.Bounds.Height);
        if (off > maxOff) off = maxOff;
        Rectangle rr = new Rectangle(e.Bounds.X, e.Bounds.Y + off, e.Bounds.Width, e.Bounds.Height);

        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        Color baseBack = selected ? SystemColors.Highlight : BackColor;
        Color rowBack = flashing ? ColorLerp.Lerp(Color.FromArgb(255, 96, 200, 128), baseBack, t) : baseBack;
        using (var b = new SolidBrush(rowBack)) e.Graphics.FillRectangle(b, rr);

        Color text = selected ? SystemColors.HighlightText : ForeColor;
        // Exact vertical centering on the measured text height, with side padding
        // so names don't hug the row edges; clip to this row so glyphs can never
        // bleed into the neighbor.
        int th = textHeight;
        if (th > rr.Height) th = rr.Height;
        Rectangle tr = new Rectangle(rr.X + PadX, rr.Y + (rr.Height - th) / 2,
            Math.Max(0, rr.Width - 2 * PadX), th);
        GraphicsState gs = e.Graphics.Save();
        e.Graphics.SetClip(rr);
        TextRenderer.DrawText(e.Graphics, Items[i].ToString(), Font, tr, text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.Graphics.Restore(gs);
    }
}

public class QuestLauncher : Form {
    private GameListBox gameListBox;
    private TextBox searchBox;
    private TextBox newGameNameBox;
    private TextBox newExeNameBox;
    private TextBox newDurationBox;
    private IconButton startButton;
    private IconButton stopButton;
    private IconButton deleteButton;
    private IconButton addButton;
    private IconButton themeButton;
    private IconButton githubButton;
    private Label statusLabel;
    private Label exeLabel;
    private ToolTip toolTip;
    private Process spawnedProcess;
    private string activeFakeDir;
    private bool isDark = false;

    // Emulation timer
    private System.Windows.Forms.Timer clockTimer;
    private DateTime missionStart;
    private int missionTargetMinutes; // 0 = no target

    // Animation
    private System.Windows.Forms.Timer themeTimer;

    // Configs stored in %AppData%\DiscordQuestCompleter
    private static readonly string DataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DiscordQuestCompleter");
    private static readonly string ConfigPath = Path.Combine(DataDir, "games.json");
    private static readonly string ThemePath = Path.Combine(DataDir, "theme.txt");
    private static readonly string LegacyConfigPath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "games.json");
    private static readonly string LegacyThemePath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "theme.txt");

    private Dictionary<string, GameEntry> allGames;

    // Theme palette
    private static readonly Color DarkBack = Color.FromArgb(24, 26, 34);
    private static readonly Color DarkPanel = Color.FromArgb(38, 41, 55);
    private static readonly Color DarkText = Color.FromArgb(235, 238, 245);
    private static readonly Color LightText = Color.FromArgb(20, 20, 20);

    public QuestLauncher() {
        LoadGames();
        isDark = LoadTheme();

        this.Text = "Discord Quest Completer";
        this.ClientSize = new Size(500, 620);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.DoubleBuffered = true;
        // Increase all fonts by 2pt (controls inherit form font)
        this.Font = new Font(this.Font.FontFamily, this.Font.Size + 2);
        // Apply form icon from embedded .exe icon (taskbar, Alt+Tab, titlebar)
        try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        int M = 20, W = 460;
        int y = 14;

        // Search
        Label searchLabel = new Label { Text = "Buscar jogo", Location = new Point(M, y), Width = 120, Height = 24 };
        y += 28;
        searchBox = new TextBox { Location = new Point(M, y), Width = W, Height = 28 };
        searchBox.TextChanged += (s, e) => {
            UpdateList();
            if (gameListBox.Items.Count > 0) gameListBox.SelectedIndex = 0;
        };
        y += 36;

        // Game list
        gameListBox = new GameListBox { Location = new Point(M, y), Width = W, Height = 240, IntegralHeight = false };
        gameListBox.SelectedIndexChanged += UpdateExeLabel;
        y += 256;

        // Executable used by emulator
        Label exeCaption = new Label { Text = "Executável usado no emulador", Location = new Point(M, y), Width = 280, Height = 24 };
        y += 26;
        exeLabel = new Label {
            Text = "—",
            Location = new Point(M, y),
            Width = W,
            Height = 28,
            Font = new Font(this.Font, FontStyle.Bold),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        y += 36;

        // Action buttons (icon-only)
        int btnY = y;
        startButton = new IconButton("play") { Location = new Point(M, btnY), Width = 140, Height = 44 };
        startButton.Click += StartMission;

        stopButton = new IconButton("stop") { Location = new Point(M + 160, btnY), Width = 140, Height = 44, Enabled = false };
        stopButton.Click += StopMission;

        deleteButton = new IconButton("trash") { Location = new Point(M + 320, btnY), Width = 140, Height = 44 };
        deleteButton.Click += DeleteGame;
        y += 54;

        // Add game
        Label addLabel = new Label { Text = "Adicionar jogo (Nome | Executável | Duração min)", Location = new Point(M, y), Width = 360, Height = 24 };
        y += 28;
        newGameNameBox = new TextBox { Location = new Point(M, y), Width = 170, Height = 28, Text = "Nome do jogo", Tag = "Nome do jogo" };
        newGameNameBox.Enter += (s, e) => { if (newGameNameBox.Text == (string)newGameNameBox.Tag) newGameNameBox.Text = ""; };
        newGameNameBox.Leave += (s, e) => { if (string.IsNullOrWhiteSpace(newGameNameBox.Text)) newGameNameBox.Text = (string)newGameNameBox.Tag; };

        newExeNameBox = new TextBox { Location = new Point(M + 180, y), Width = 130, Height = 28, Text = "jogo.exe", Tag = "jogo.exe" };
        newExeNameBox.Enter += (s, e) => { if (newExeNameBox.Text == (string)newExeNameBox.Tag) newExeNameBox.Text = ""; };
        newExeNameBox.Leave += (s, e) => { if (string.IsNullOrWhiteSpace(newExeNameBox.Text)) newExeNameBox.Text = (string)newExeNameBox.Tag; };

        newDurationBox = new TextBox { Location = new Point(M + 320, y), Width = 70, Height = 28, Text = "0", Tag = "0" };
        newDurationBox.Enter += (s, e) => { if (newDurationBox.Text == (string)newDurationBox.Tag) newDurationBox.Text = ""; };
        newDurationBox.Leave += (s, e) => { if (string.IsNullOrWhiteSpace(newDurationBox.Text)) newDurationBox.Text = (string)newDurationBox.Tag; };
        addButton = new IconButton("plus") { Location = new Point(M + 400, y - 1), Width = 30, Height = 30 };
        addButton.Click += AddGame;
        y += 40;

        // Status
        statusLabel = new Label {
            Text = "Status: Pronto",
            Location = new Point(M, y),
            Width = W,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        y += 30;

        // Theme toggle
        themeButton = new IconButton("moon") { Location = new Point(M, y), Width = 40, Height = 28 };
        themeButton.Click += ToggleTheme;

        // GitHub button
        toolTip = new ToolTip();
        githubButton = new IconButton("github") { Location = new Point(M + W - 40, y), Width = 40, Height = 28 };
        githubButton.Click += (s, e) => {
            try { Process.Start("https://github.com/dicyp-eng"); } catch { }
        };
        toolTip.SetToolTip(githubButton, "Ver perfil no GitHub");

        this.Controls.AddRange(new Control[] { searchLabel, searchBox, gameListBox, exeCaption, exeLabel,
            startButton, stopButton, deleteButton, addLabel, newGameNameBox, newExeNameBox, newDurationBox, addButton,
            statusLabel, themeButton, githubButton });

        ApplyTheme();
        UpdateList();
        this.FormClosing += FormClosingHandler;

        toolTip.SetToolTip(startButton, "Iniciar emulação (Play)");
        toolTip.SetToolTip(stopButton, "Parar emulação (Stop)");
        toolTip.SetToolTip(deleteButton, "Excluir jogo selecionado");
        toolTip.SetToolTip(addButton, "Adicionar novo jogo");
        toolTip.SetToolTip(themeButton, "Alternar tema claro/escuro");

        // Keyboard shortcuts
        this.KeyPreview = true;
        this.KeyDown += (s, e) => {
            if (e.KeyCode == Keys.Space && !e.Control && !e.Alt) {
                if (startButton.Enabled) StartMission(null, null);
                else if (stopButton.Enabled) StopMission(null, null);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete && !e.Control && !e.Alt) {
                if (gameListBox.Focused) DeleteGame(null, null);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.N) {
                newGameNameBox.Focus(); newGameNameBox.SelectAll();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.T) {
                ToggleTheme(null, null);
                e.Handled = true;
            }
        };
        // Enter in searchBox -> focus list
        searchBox.KeyDown += (s, e) => {
            if (e.KeyCode == Keys.Enter) { gameListBox.Focus(); e.Handled = true; }
        };
        // Enter in add boxes -> AddGame
        newGameNameBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { AddGame(null, null); e.Handled = true; } };
        newExeNameBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { AddGame(null, null); e.Handled = true; } };
        // Double-click list -> Play
        gameListBox.DoubleClick += (s, e) => { if (startButton.Enabled) StartMission(null, null); };
    }

    // Items are populated before the form handle exists, so the owner-drawn rows never
    // get their first WM_DRAWITEM until something invalidates them. Force a full
    // repaint the moment the window appears so the list is not blank on open.
    protected override void OnShown(System.EventArgs e) {
        base.OnShown(e);
        gameListBox.RepaintItems();
    }

    private string RealText(TextBox tb) {
        return tb.Text == (string)tb.Tag ? "" : tb.Text.Trim();
    }

    private void AddGame(object sender, EventArgs e) {
        string name = RealText(newGameNameBox);
        string exe = RealText(newExeNameBox);
        string durStr = RealText(newDurationBox);
        int duration = 0;
        int.TryParse(durStr, out duration);

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(exe)) {
            MessageBox.Show("Preencha o nome do jogo e o executável.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        // Validate exe name: only filename, no path traversal, alphanumeric + ._- only
        exe = Path.GetFileName(exe);
        if (!System.Text.RegularExpressions.Regex.IsMatch(exe, @"^[A-Za-z0-9._-]+\.exe$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) {
            MessageBox.Show("Nome do executável inválido. Use apenas letras, números, . _ - e termine com .exe", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (allGames.ContainsKey(name)) {
            MessageBox.Show("Já existe um jogo com este nome.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        allGames[name] = new GameEntry { Exe = exe, TargetMinutes = duration };
        if (SaveGames()) {
            newGameNameBox.Text = (string)newGameNameBox.Tag;
            newExeNameBox.Text = (string)newExeNameBox.Tag;
            newDurationBox.Text = (string)newDurationBox.Tag;
            UpdateList();
            gameListBox.StartAddAnimation(name);
            statusLabel.Text = "Status: Jogo adicionado — " + name;
        }
    }

    private void DeleteGame(object sender, EventArgs e) {
        if (gameListBox.SelectedItem == null) return;
        string name = (string)gameListBox.SelectedItem;
        if (MessageBox.Show("Excluir \"" + name + "\" da lista?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        allGames.Remove(name);
        if (SaveGames()) UpdateList();
    }

    private void UpdateExeLabel(object sender, EventArgs e) {
        if (gameListBox.SelectedItem == null) { exeLabel.Text = "—"; return; }
        string name = (string)gameListBox.SelectedItem;
        GameEntry entry;
        exeLabel.Text = allGames.TryGetValue(name, out entry) ? entry.Exe : "—";
    }

    private void UpdateList() {
        string filter = searchBox.Text.ToLowerInvariant();
        int selectedIdx = gameListBox.SelectedIndex;
        string selectedName = gameListBox.SelectedItem as string;
        int topIdx = gameListBox.TopIndex;

        gameListBox.BeginUpdate();
        gameListBox.Items.Clear();
        gameListBox.RefreshRowHeight(); // safe now that the list is empty
        foreach (var kv in allGames.OrderBy(k => k.Key)) {
            if (string.IsNullOrEmpty(filter) ||
                kv.Key.ToLowerInvariant().Contains(filter) ||
                kv.Value.Exe.ToLowerInvariant().Contains(filter))
                gameListBox.Items.Add(kv.Key);
        }
        gameListBox.EndUpdate();

        // Restore selection if possible
        if (!string.IsNullOrEmpty(selectedName) && gameListBox.Items.Contains(selectedName))
            gameListBox.SelectedItem = selectedName;
        else if (selectedIdx >= 0 && selectedIdx < gameListBox.Items.Count)
            gameListBox.SelectedIndex = selectedIdx;
        else if (gameListBox.Items.Count > 0)
            gameListBox.SelectedIndex = 0;

        // Restore scroll position
        if (topIdx >= 0 && topIdx < gameListBox.Items.Count)
            gameListBox.TopIndex = topIdx;
    }

    private void StartMission(object sender, EventArgs e) {
        if (gameListBox.SelectedItem == null) return;
        string gameName = (string)gameListBox.SelectedItem;
        GameEntry entry;
        if (!allGames.TryGetValue(gameName, out entry)) return;

        missionStart = DateTime.Now;
        missionTargetMinutes = entry.TargetMinutes;

        string safeName = SanitizeFolderName(gameName);
        activeFakeDir = Path.Combine(DataDir, "fake_games", safeName);
        string targetExe = Path.Combine(activeFakeDir, entry.Exe);

        try {
            if (Directory.Exists(activeFakeDir)) Directory.Delete(activeFakeDir, true);
            Directory.CreateDirectory(activeFakeDir);
            File.Copy(Application.ExecutablePath, targetExe, true);

            var psi = new System.Diagnostics.ProcessStartInfo {
                FileName = targetExe,
                Arguments = "--ghost \"" + safeName + "\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            spawnedProcess = System.Diagnostics.Process.Start(psi);
            if (spawnedProcess == null) throw new Exception("Falha ao iniciar processo.");

            startButton.Enabled = false;
            stopButton.Enabled = true;

            clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            clockTimer.Tick += ClockTick;
            clockTimer.Start();
            UpdateStatusLabel();
        }
        catch (Exception ex) {
            MessageBox.Show("Erro ao iniciar emulação:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            new System.Threading.Thread(() => TryDeleteDir(activeFakeDir, 3)).Start();
            startButton.Enabled = true;
            stopButton.Enabled = false;
        }
    }

    private void ClockTick(object sender, EventArgs e) {
        TimeSpan elapsed = DateTime.Now - missionStart;
        if (missionTargetMinutes > 0 && elapsed.TotalMinutes >= missionTargetMinutes) {
            StopMission(null, null);
            statusLabel.Text = "Status: Duração alvo atingida (" + missionTargetMinutes + " min) — emulação encerrada";
            return;
        }
        UpdateStatusLabel();
    }

    private void UpdateStatusLabel() {
        TimeSpan elapsed = DateTime.Now - missionStart;
        string dur = string.Format("{0:D2}:{1:D2}", (int)elapsed.TotalMinutes, elapsed.Seconds);
        string target = missionTargetMinutes > 0 ? " / " + missionTargetMinutes + ":00" : "";
        statusLabel.Text = "Status: Emulando " + gameListBox.SelectedItem + " (" + dur + target + ")";
    }

    private void StopMission(object sender, EventArgs e) {
        var dir = activeFakeDir;
        KillSpawned();
        if (clockTimer != null) {
            clockTimer.Stop();
            clockTimer.Dispose();
            clockTimer = null;
        }
        if (!string.IsNullOrEmpty(dir)) {
            new System.Threading.Thread(() => TryDeleteDir(dir, 5)).Start();
        }
        BeginInvoke(new Action(() => {
            startButton.Enabled = true;
            stopButton.Enabled = false;
            statusLabel.Text = "Status: Emulação parada — pasta fake_games removida";
        }));
    }

    private void KillSpawned() {
        if (spawnedProcess != null) {
            try { if (!spawnedProcess.HasExited) spawnedProcess.Kill(); }
            catch { }
            spawnedProcess = null;
        }
        activeFakeDir = null;
    }

    private void FormClosingHandler(object sender, FormClosingEventArgs e) {
        if (spawnedProcess != null && !spawnedProcess.HasExited) {
            if (MessageBox.Show("Uma emulação está rodando. Parar e fechar?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) {
                e.Cancel = true; return;
            }
            KillSpawned();
        }
        if (toolTip != null) { toolTip.Dispose(); toolTip = null; }
        TryDeleteDir(Path.Combine(DataDir, "fake_games"), 5);
    }

    private static void TryDeleteDir(string dir, int retries) {
        for (int i = 0; i < retries; i++) {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); return; }
            catch { System.Threading.Thread.Sleep(300); }
        }
    }

    private string SanitizeFolderName(string name) {
        // Remove invalid filename chars
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        // Remove Windows reserved names
        string[] reserved = { "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
        string upper = name.ToUpperInvariant();
        if (Array.IndexOf(reserved, upper) >= 0) name = "_" + name;
        // Trim and limit length
        name = name.Trim('.', ' ');
        if (name.Length > 255) name = name.Substring(0, 255);
        return name;
    }

    private void ToggleTheme(object sender, EventArgs e) {
        isDark = !isDark;
        SaveTheme();
        AnimateTheme();
    }

    private void ApplyTheme() {
        Color back = isDark ? DarkBack : SystemColors.Control;
        Color panel = isDark ? DarkPanel : Color.White;
        Color text = isDark ? DarkText : LightText;
        Color disabled = isDark ? Color.FromArgb(120, 120, 140) : SystemColors.GrayText;

        this.BackColor = back;
        foreach (Control c in this.Controls) {
            if (c is Label) { c.ForeColor = text; c.BackColor = back; }
            else if (c is TextBox) { c.BackColor = panel; c.ForeColor = text; }
            else if (c is ListBox) {
                ListBox lb = (ListBox)c;
                lb.BackColor = panel;
                lb.ForeColor = text;
                lb.Invalidate(); // owner-drawn: repaint all items with the new colors
            }
            else if (c is IconButton) {
                IconButton ib = (IconButton)c;
                ib.IconColor = isDark ? Color.White : LightText;
                ib.BackColor = isDark ? Color.FromArgb(60, 65, 85) : Color.FromArgb(230, 230, 230);
                ib.FlatAppearance.MouseOverBackColor = isDark ? Color.FromArgb(80, 85, 105) : Color.FromArgb(210, 210, 210);
            }
        }
        statusLabel.ForeColor = text;
        exeLabel.ForeColor = text;
        themeButton.Glyph = isDark ? "moon" : "sun";
        themeButton.Invalidate();
        // GitHub button icon is static (octocat), no theme change
    }

    private void AnimateTheme() {
        if (themeTimer != null) { themeTimer.Stop(); themeTimer.Dispose(); themeTimer = null; }
        var fromBack = this.BackColor;
        var fromText = statusLabel.ForeColor;
        var fromIcon = Color.White;
        var fromBtn = Color.FromArgb(230, 230, 230);
        var fromBtnHover = Color.FromArgb(210, 210, 210);
        var fromPanel = Color.White;
        var panelCtl = this.Controls.OfType<ListBox>().FirstOrDefault();
        if (panelCtl != null) fromPanel = panelCtl.BackColor;
        foreach (Control c in this.Controls) {
            if (c is IconButton) {
                var ib = (IconButton)c;
                fromBtn = ib.BackColor;
                fromBtnHover = ib.FlatAppearance.MouseOverBackColor;
                fromIcon = ib.IconColor;
                break;
            }
        }
        var toBack = isDark ? DarkBack : SystemColors.Control;
        var toPanel = isDark ? DarkPanel : Color.White;
        var toText = isDark ? DarkText : LightText;
        var toBtn = isDark ? Color.FromArgb(60, 65, 85) : Color.FromArgb(230, 230, 230);
        var toBtnHover = isDark ? Color.FromArgb(80, 85, 105) : Color.FromArgb(210, 210, 210);
        var toIcon = isDark ? Color.White : LightText;
        var toGithubIcon = isDark ? Color.White : LightText; // GitHub button icon color

        int total = 18;
        themeTimer = new System.Windows.Forms.Timer { Interval = 16 };
        int i = 0;
        themeTimer.Tick += (s, ev) => {
            i++;
            float t = (float)i / total;
            float e = 1f - (1f - t) * (1f - t); // easeOutQuad
            this.BackColor = LerpColor(fromBack, toBack, e);
            foreach (Control c in this.Controls) {
                if (c is Label) {
                    Label l = (Label)c;
                    l.ForeColor = LerpColor(fromText, toText, e);
                    l.BackColor = LerpColor(fromBack, toBack, e);
                }
                else if (c is TextBox) {
                    TextBox tbox = (TextBox)c;
                    tbox.BackColor = LerpColor(fromPanel, toPanel, e);
                    tbox.ForeColor = LerpColor(fromText, toText, e);
                }
                else if (c is ListBox) {
                    ListBox lb = (ListBox)c;
                    lb.BackColor = LerpColor(fromPanel, toPanel, e);
                    lb.ForeColor = LerpColor(fromText, toText, e);
                    lb.Invalidate(); // owner-drawn: repaint all items with new colors
                }
                else if (c is IconButton) {
                    IconButton ib = (IconButton)c;
                    ib.IconColor = LerpColor(fromIcon, toIcon, e);
                    ib.BackColor = LerpColor(fromBtn, toBtn, e);
                    ib.FlatAppearance.MouseOverBackColor = LerpColor(fromBtnHover, toBtnHover, e);
                    ib.Invalidate();
                }
            }
            statusLabel.ForeColor = LerpColor(fromText, toText, e);
            exeLabel.ForeColor = LerpColor(fromText, toText, e);
            if (i >= total) {
                themeTimer.Stop();
                themeTimer.Dispose();
                themeTimer = null;
                themeButton.Glyph = isDark ? "moon" : "sun";
                themeButton.Invalidate();
                ApplyTheme(); // snap to exact target colors
            }
        };
        themeTimer.Start();
    }

    private static Color LerpColor(Color a, Color b, float t) {
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t + 0.5f),
            (int)(a.R + (b.R - a.R) * t + 0.5f),
            (int)(a.G + (b.G - a.G) * t + 0.5f),
            (int)(a.B + (b.B - a.B) * t + 0.5f));
    }

    private bool LoadTheme() {
        try { return File.Exists(ThemePath) && File.ReadAllText(ThemePath).Trim() == "dark"; } catch { return false; }
    }
    private void SaveTheme() { try { Directory.CreateDirectory(DataDir); File.WriteAllText(ThemePath, isDark ? "dark" : "light"); } catch { } }

    private void LoadGames() {
        MigrateLegacyConfig();
        if (File.Exists(ConfigPath)) {
            try {
                string json = File.ReadAllText(ConfigPath);
                var loaded = new JavaScriptSerializer().Deserialize<Dictionary<string, GameEntry>>(json);
                allGames = new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
                if (loaded != null) {
                    foreach (KeyValuePair<string, GameEntry> kv in loaded) {
                        string name = kv.Key != null ? kv.Key.Trim() : "";
                        GameEntry entry = kv.Value;
                        if (string.IsNullOrEmpty(name) || entry == null || string.IsNullOrEmpty(entry.Exe)) continue;
                        entry.Exe = Path.GetFileName(entry.Exe);
                        if (!System.Text.RegularExpressions.Regex.IsMatch(entry.Exe, @"^[A-Za-z0-9._-]+\.exe$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue;
                        allGames[name] = entry;
                    }
                }
            } catch { allGames = new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase); }
        } else {
            allGames = new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
        }
        if (allGames.Count == 0) {
            var defaults = DefaultGamesJson();
            foreach (var kv in defaults) allGames[kv.Key] = new GameEntry { Exe = kv.Value, TargetMinutes = 0 };
            SaveGames();
        }
    }

    private void MigrateLegacyConfig() {
        if (File.Exists(LegacyConfigPath) && !File.Exists(ConfigPath)) {
            try { Directory.CreateDirectory(DataDir); File.Move(LegacyConfigPath, ConfigPath); } catch { }
        }
        if (File.Exists(LegacyThemePath) && !File.Exists(ThemePath)) {
            try { File.Move(LegacyThemePath, ThemePath); } catch { }
        }
    }

    private bool SaveGames() {
        try { Directory.CreateDirectory(DataDir); File.WriteAllText(ConfigPath, new JavaScriptSerializer().Serialize(allGames)); return true; }
        catch (Exception ex) { MessageBox.Show("Erro ao salvar: " + ex.Message); return false; }
    }

    private Dictionary<string, string> DefaultGamesJson() {
        return new Dictionary<string, string> {
            { "Among Us", "Among Us.exe" },
            { "Apex Legends", "r5apex.exe" },
            { "Baldur's Gate 3", "bg3.exe" },
            { "Dead by Daylight", "DeadByDaylight.exe" },
            { "Destiny 2", "destiny2.exe" },
            { "Dota 2", "dota2.exe" },
            { "Elden Ring", "eldenring.exe" },
            { "Fall Guys", "FallGuys_client.exe" },
            { "Fortnite", "FortniteClient-Win64-Shipping.exe" },
            { "Genshin Impact", "GenshinImpact.exe" },
            { "Hades", "Hades.exe" },
            { "League of Legends", "League of Legends.exe" },
            { "Minecraft", "Minecraft.Windows.exe" },
            { "Phasmophobia", "Phasmophobia.exe" },
            { "Rocket League", "RocketLeague.exe" },
            { "Stardew Valley", "Stardew Valley.exe" },
            { "Terraria", "Terraria.exe" },
            { "The Finals", "TheFinals.exe" },
            { "Valheim", "valheim.exe" },
            { "Valorant", "VALORANT-Win64-Shipping.exe" },
            { "Vampire Survivors", "VampireSurvivors.exe" },
            { "Warframe", "Warframe.x64.exe" },
            { "Wizard of Legend", "WizardOfLegend.exe" }
        };
    }

    [STAThread]
    static void Main(string[] args) {
        if (args.Length >= 2 && args[0] == "--ghost") {
            RunGhostWindow(args[1]);
        } else {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Show UI immediately, cleanup in background to avoid startup delay
            QuestLauncher mainForm = new QuestLauncher();
            new System.Threading.Thread(() => {
                System.Threading.Thread.Sleep(1000); // Wait for UI to show
                CleanupOrphanedSessions();
            }).Start();

            Application.Run(mainForm);
        }
    }

    private static void CleanupOrphanedSessions() {
        string fakeRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DiscordQuestCompleter", "fake_games");
        if (!Directory.Exists(fakeRoot)) return;

        var myExePath = Application.ExecutablePath;
        int cleaned = 0;
        foreach (string dir in Directory.GetDirectories(fakeRoot)) {
            string exePath = Path.Combine(dir, Path.GetFileName(myExePath));
            if (File.Exists(exePath)) {
                // Try to kill any process running from this fake exe
                foreach (var proc in Process.GetProcesses()) {
                    try {
                        string procPath = null;
                        try { procPath = proc.MainModule.FileName; } catch { }
                        if (!string.IsNullOrEmpty(procPath) &&
                            procPath.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) {
                            proc.Kill();
                            cleaned++;
                        }
                    } catch { /* access denied or process already gone */ }
                }
                // Delete the whole game folder
                try { Directory.Delete(dir, true); } catch { }
            }
        }
        if (cleaned > 0) {
            // Log cleaned sessions silently to console or status if available
            Console.WriteLine("Limpou " + cleaned + " sessão(ões) órfã(s).");
        }
    }

    static void RunGhostWindow(string title) {
        Form ghost = new Form {
            Text = title,
            BackColor = Color.Black,
            Size = new Size(800, 600),
            StartPosition = FormStartPosition.CenterScreen,
            ShowInTaskbar = false,
            TopMost = false
        };
        try { ghost.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        ghost.Controls.Add(new Label {
            Text = "Emulando: " + title,
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        });
        Application.Run(ghost);
    }
}
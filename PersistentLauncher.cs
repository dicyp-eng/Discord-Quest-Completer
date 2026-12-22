using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

public class IconButton : Button {
    public string Glyph;
    public Color IconColor = Color.White;

    public IconButton(string glyph) {
        Glyph = glyph;
        Text = "";
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        TextAlign = ContentAlignment.MiddleCenter;
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        Color c = Enabled ? IconColor : Color.Gray;
        DrawGlyph(e.Graphics, ClientRectangle, Glyph, c);
    }

    protected override void OnEnabledChanged(EventArgs e) {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    public void SetGlyph(string glyph) { Glyph = glyph; Invalidate(); }

    public static void DrawGlyph(Graphics g, RectangleF r, string glyph, Color c) {
        using (Pen pen = new Pen(c, 3f)) {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
            float s = (float)Math.Min(r.Width, r.Height) * 0.33f;
            float cx = r.Left + r.Width / 2f;
            float cy = r.Top + r.Height / 2f;

            if (glyph == "play") {
                using (Brush b = new SolidBrush(c)) {
                    Point[] tri = {
                        new Point((int)(cx - s * 0.7f), (int)(cy - s)),
                        new Point((int)(cx - s * 0.7f), (int)(cy + s)),
                        new Point((int)(cx + s), (int)cy)
                    };
                    g.FillPolygon(b, tri);
                }
            }
            else if (glyph == "stop") {
                using (Brush b = new SolidBrush(c))
                    g.FillRectangle(b, (int)(cx - s * 0.9f), (int)(cy - s * 0.9f), (int)(s * 1.8f), (int)(s * 1.8f));
            }
            else if (glyph == "trash") {
                // tampa
                g.DrawLine(pen, (float)(cx - s), (float)(cy - s * 0.35f), (float)(cx + s), (float)(cy - s * 0.35f));
                g.DrawLine(pen, (float)(cx - s * 0.35f), (float)(cy - s * 0.75f), (float)(cx + s * 0.35f), (float)(cy - s * 0.75f));
                g.DrawLine(pen, (float)(cx - s * 0.35f), (float)(cy - s * 0.75f), (float)(cx - s * 0.35f), (float)(cy - s * 0.35f));
                g.DrawLine(pen, (float)(cx + s * 0.35f), (float)(cy - s * 0.75f), (float)(cx + s * 0.35f), (float)(cy - s * 0.35f));
                // corpo
                Point[] body = {
                    new Point((int)(cx - s * 0.75f), (int)(cy - s * 0.35f)),
                    new Point((int)(cx + s * 0.75f), (int)(cy - s * 0.35f)),
                    new Point((int)(cx + s * 0.55f), (int)(cy + s)),
                    new Point((int)(cx - s * 0.55f), (int)(cy + s))
                };
                g.DrawPolygon(pen, body);
                using (Pen thin = new Pen(c, 2f)) {
                    float y0 = cy - s * 0.1f, y1 = cy + s * 0.7f;
                    g.DrawLine(thin, (float)(cx - s * 0.3f), y0, (float)(cx - s * 0.3f), y1);
                    g.DrawLine(thin, (float)cx, y0, (float)cx, y1);
                    g.DrawLine(thin, (float)(cx + s * 0.3f), y0, (float)(cx + s * 0.3f), y1);
                }
            }
            else if (glyph == "sun") {
                float rad = s * 0.55f;
                using (Brush b = new SolidBrush(c))
                    g.FillEllipse(b, (float)(cx - rad), (float)(cy - rad), rad * 2, rad * 2);
                for (int i = 0; i < 8; i++) {
                    double ang = i * Math.PI / 4;
                    g.DrawLine(pen,
                        (float)(cx + Math.Cos(ang) * (rad + s * 0.25f)), (float)(cy + Math.Sin(ang) * (rad + s * 0.25f)),
                        (float)(cx + Math.Cos(ang) * (rad + s * 0.6f)), (float)(cy + Math.Sin(ang) * (rad + s * 0.6f)));
                }
            }
            else if (glyph == "moon") {
                float rad = s * 0.9f;
                g.DrawArc(pen, (float)(cx - rad), (float)(cy - rad), rad * 2, rad * 2, 40, 280);
                g.DrawArc(pen, (float)(cx - rad * 0.2f), (float)(cy - rad * 0.6f), rad * 1.3f, rad * 1.3f, 140, 260);
            }
            else if (glyph == "plus") {
                g.DrawLine(pen, (float)(cx - s * 0.8f), (float)cy, (float)(cx + s * 0.8f), (float)cy);
                g.DrawLine(pen, (float)cx, (float)(cy - s * 0.8f), (float)cx, (float)(cy + s * 0.8f));
            }
        }
    }
}

public class QuestLauncher : Form {
    private ListBox gameListBox;
    private TextBox searchBox;
    private TextBox newGameNameBox;
    private TextBox newExeNameBox;
    private IconButton startButton;
    private IconButton stopButton;
    private IconButton deleteButton;
    private IconButton addButton;
    private IconButton themeButton;
    private Label statusLabel;
    private Label exeLabel;
    private ToolTip toolTip;
    private Process spawnedProcess;
    private string activeFakeDir;
    private bool isDark = false;

    // Configs ficam fora da pasta do exe: %AppData%\DiscordQuestCompleter
    private static readonly string DataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DiscordQuestCompleter");
    private static readonly string ConfigPath = Path.Combine(DataDir, "games.json");
    private static readonly string ThemePath = Path.Combine(DataDir, "theme.txt");
    private static readonly string LegacyConfigPath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "games.json");
    private static readonly string LegacyThemePath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "theme.txt");

    private Dictionary<string, string> allGames;

    // Paleta do tema
    private static readonly Color DarkBack = Color.FromArgb(24, 26, 34);
    private static readonly Color DarkPanel = Color.FromArgb(38, 41, 55);
    private static readonly Color DarkText = Color.FromArgb(235, 238, 245);
    private static readonly Color LightText = Color.FromArgb(20, 20, 20);

    public QuestLauncher() {
        LoadGames();
        isDark = LoadTheme();

        this.Text = "Discord Quest Completer";
        this.ClientSize = new Size(500, 570);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        // Aumenta todas as letras em 2 pontos (controles herdam a fonte do form)
        this.Font = new Font(this.Font.FontFamily, this.Font.Size + 2);
        // Define o ícone do formulário (barra de tarefas, Alt+Tab, etc.)
        // Extrai o ícone embutido no próprio .exe via /win32icon (nada de arquivo externo).
        try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { }

        int M = 20, W = 460; // margem e largura útil

        // Busca
        Label searchLabel = new Label { Text = "Buscar jogo", Location = new Point(M, 18), Width = 120 };
        searchBox = new TextBox { Location = new Point(M, 40), Width = W };
        searchBox.TextChanged += (s, e) => UpdateList();

        // Lista de jogos
        gameListBox = new ListBox { Location = new Point(M, 70), Width = W, Height = 210 };
        gameListBox.SelectedIndexChanged += UpdateExeLabel;

        // Executável usado no emulador
        Label exeCaption = new Label { Text = "Executável usado no emulador", Location = new Point(M, 298), Width = 220 };
        exeLabel = new Label {
            Text = "—",
            Location = new Point(M, 320),
            Width = W,
            Height = 26,
            Font = new Font(this.Font, FontStyle.Bold),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        // Ações (ícones)
        startButton = new IconButton("play") { Location = new Point(M, 362), Width = 140, Height = 44 };
        startButton.Click += StartMission;

        stopButton = new IconButton("stop") { Location = new Point(M + 160, 362), Width = 140, Height = 44, Enabled = false };
        stopButton.Click += StopMission;

        deleteButton = new IconButton("trash") { Location = new Point(M + 320, 362), Width = 140, Height = 44 };
        deleteButton.Click += DeleteGame;

        // Adicionar
        Label addLabel = new Label { Text = "Adicionar jogo (Nome do jogo | Executável)", Location = new Point(M, 422), Width = 300 };
        newGameNameBox = new TextBox { Location = new Point(M, 444), Width = 240, Text = "Nome do jogo", Tag = "Nome do jogo" };
        newExeNameBox = new TextBox { Location = new Point(M + 248, 444), Width = 172, Text = "jogo.exe", Tag = "jogo.exe" };
        addButton = new IconButton("plus") { Location = new Point(M + 432, 442), Width = 28, Height = 28 };
        addButton.Click += AddGame;

        // Status
        statusLabel = new Label {
            Text = "Status: Pronto",
            Location = new Point(M, 490),
            Width = W,
            Height = 24,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };

        // Alternar tema
        themeButton = new IconButton("moon") { Location = new Point(M, 524), Width = 40, Height = 28 };
        themeButton.Click += ToggleTheme;

        this.Controls.AddRange(new Control[] { searchLabel, searchBox, gameListBox, exeCaption, exeLabel,
            startButton, stopButton, deleteButton, addLabel, newGameNameBox, newExeNameBox, addButton,
            statusLabel, themeButton });

        // Tooltips dos botões de ícone
        toolTip = new ToolTip();
        toolTip.SetToolTip(startButton, "Iniciar missão");
        toolTip.SetToolTip(stopButton, "Parar missão");
        toolTip.SetToolTip(deleteButton, "Excluir jogo da lista");
        toolTip.SetToolTip(addButton, "Adicionar jogo à lista");
        toolTip.SetToolTip(themeButton, "Alternar tema claro/escuro");

        this.FormClosing += FormClosingHandler;

        ApplyTheme();
        UpdateList();
    }

    // Jogos padrão embutidos no executável (não precisa de games.json)
    private const string DefaultGamesJson = @"{""Genshin Impact"":""genshinimpact.exe"",""Honkai: Star Rail"":""games/starrail.exe"",""Zenless Zone Zero"":""zenlesszonezero game/zenlesszonezero.exe"",""Fortnite"":""fortniteclient-win64-shipping.exe"",""VALORANT"":""win64/valorant-win64-shipping.exe"",""Minecraft"":""content/minecraft.exe"",""The Sims 4"":""ts4_x64.exe"",""Call of Duty: Modern Warfare III"":""cod23/cod23-cod.exe"",""PUBG: BATTLEGROUNDS"":""win64/tslgame.exe"",""THE FINALS"":""win64/discovery.exe"",""Marvel Rivals"":""win64/marvel.exe"",""Lost Ark"":""win64/lostark.exe"",""Yu-Gi-Oh! Master Duel"":""yu-gi-oh!  master duel/masterduel.exe"",""Crossfire"":""crossfire.exe"",""Resident Evil"":""bhd.exe"",""ROBLOX"":""roblox.exe"",""League of Legends"":""league of legends.exe"",""Warframe"":""warframe.exe"",""Apex Legends"":""apex legends/r5apex.exe"",""Overwatch"":""overwatch.exe"",""Brawlhalla"":""brawlhalla.exe"",""Path of Exile"":""path of exile/pathofexile.exe""}";

    private static Dictionary<string, string> DeserializeGames(string json) {
        var result = new Dictionary<string, string>();
        try {
            Dictionary<string, string> loaded = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(json);
            if (loaded != null) {
                foreach (var kv in loaded) {
                    if (!string.IsNullOrEmpty(kv.Key)) result[kv.Key] = kv.Value;
                }
            }
        } catch {
            result = new Dictionary<string, string>();
        }
        return result;
    }

    private void LoadGames() {
        MigrateLegacyConfig();
        if (File.Exists(ConfigPath)) {
            // lista do usuário (adicionadas/excluídas em execuções anteriores)
            allGames = DeserializeGames(File.ReadAllText(ConfigPath));
        } else {
            // sem arquivo: usa a lista padrão embutida no executável
            allGames = DeserializeGames(DefaultGamesJson);
        }
    }

    // Move os antigos games.json/theme.txt (que ficavam ao lado do exe) para %AppData%
    private static void MigrateLegacyConfig() {
        try {
            if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
            if (!File.Exists(ConfigPath) && File.Exists(LegacyConfigPath))
                File.Move(LegacyConfigPath, ConfigPath);
            if (!File.Exists(ThemePath) && File.Exists(LegacyThemePath))
                File.Move(LegacyThemePath, ThemePath);
        } catch { }
    }

    private bool SaveGames() {
        try {
            if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
            File.WriteAllText(ConfigPath, new JavaScriptSerializer().Serialize(allGames));
            return true;
        } catch (Exception ex) {
            statusLabel.Text = "Erro ao salvar jogos: " + ex.Message;
            return false;
        }
    }

    private bool LoadTheme() {
        try {
            if (File.Exists(ThemePath)) return File.ReadAllText(ThemePath).Trim() == "dark";
            if (File.Exists(LegacyThemePath)) return File.ReadAllText(LegacyThemePath).Trim() == "dark";
        } catch { }
        return false;
    }

    private void SaveTheme() {
        try {
            if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
            File.WriteAllText(ThemePath, isDark ? "dark" : "light");
        } catch { }
    }

    private void ToggleTheme(object sender, EventArgs e) {
        isDark = !isDark;
        SaveTheme();
        ApplyTheme();
    }

    private void ApplyTheme() {
        Color back = isDark ? DarkBack : SystemColors.Control;
        Color text = isDark ? DarkText : LightText;
        Color panelBack = isDark ? DarkPanel : Color.White;
        Color panelText = isDark ? DarkText : Color.Black;

        this.BackColor = back;
        this.ForeColor = text;

        foreach (Control c in this.Controls) {
            Label lbl = c as Label;
            if (lbl != null) lbl.ForeColor = text;
        }

        searchBox.BackColor = panelBack;
        searchBox.ForeColor = panelText;
        gameListBox.BackColor = panelBack;
        gameListBox.ForeColor = panelText;
        newGameNameBox.BackColor = panelBack;
        newGameNameBox.ForeColor = panelText;
        newExeNameBox.BackColor = panelBack;
        newExeNameBox.ForeColor = panelText;

        if (isDark) {
            startButton.BackColor = Color.FromArgb(52, 140, 84);
            stopButton.BackColor = Color.FromArgb(160, 60, 60);
            deleteButton.BackColor = Color.FromArgb(140, 120, 40);
        } else {
            startButton.BackColor = Color.FromArgb(120, 190, 120);
            stopButton.BackColor = Color.FromArgb(220, 140, 140);
            deleteButton.BackColor = Color.FromArgb(225, 200, 110);
        }
        startButton.IconColor = Color.White;
        stopButton.IconColor = Color.White;
        deleteButton.IconColor = Color.White;

        Color plusColor = isDark ? DarkText : LightText;
        addButton.BackColor = panelBack;
        addButton.IconColor = plusColor;

        exeLabel.ForeColor = isDark ? Color.FromArgb(140, 160, 255) : Color.Navy;
        themeButton.SetGlyph(isDark ? "moon" : "sun");
        themeButton.BackColor = panelBack;
        themeButton.IconColor = isDark ? Color.FromArgb(255, 215, 130) : Color.FromArgb(240, 180, 0);
    }

    private void UpdateList() {
        string current = gameListBox.SelectedItem == null ? null : gameListBox.SelectedItem.ToString();
        string filter = searchBox.Text.Trim().ToLower();
        var matches = allGames.Keys
            .Where(k => string.IsNullOrEmpty(filter) || k.ToLower().Contains(filter))
            .OrderBy(k => k)
            .Take(500)
            .ToList();
        gameListBox.Items.Clear();
        foreach (var game in matches) gameListBox.Items.Add(game);
        int keep = current == null ? -1 : matches.IndexOf(current);
        if (keep < 0) keep = 0;
        if (gameListBox.Items.Count > 0) gameListBox.SelectedIndex = keep;
        else UpdateExeLabel(null, null);
    }

    private void UpdateExeLabel(object sender, EventArgs e) {
        if (gameListBox.SelectedItem == null) {
            exeLabel.Text = "—";
            return;
        }
        string gameName = gameListBox.SelectedItem.ToString();
        string exe = null;
        if (allGames.TryGetValue(gameName, out exe)) {
            exeLabel.Text = "→ " + exe;
        } else {
            exeLabel.Text = "—";
        }
    }

    private string RealText(TextBox box) {
        // devolve "" se o campo ainda contém o texto-padrão (placeholder)
        string t = box.Text.Trim();
        object tag = box.Tag;
        if (tag != null && t == tag.ToString().Trim()) return "";
        return t;
    }

    private void AddGame(object sender, EventArgs e) {
        string name = RealText(newGameNameBox);
        string exe = RealText(newExeNameBox);
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(exe)) {
            statusLabel.Text = "Preencha o nome e o executável.";
            return;
        }
        if (string.IsNullOrEmpty(Path.GetFileName(exe))) {
            statusLabel.Text = "Executável inválido: informe o nome do arquivo .exe.";
            return;
        }
        if (allGames.ContainsKey(name)) {
            statusLabel.Text = "Jogo já está na lista: " + name;
            return;
        }
        allGames.Add(name, exe);
        SaveGames();
        UpdateList();
        newGameNameBox.Text = "Nome do jogo";
        newExeNameBox.Text = "jogo.exe";
        statusLabel.Text = "Jogo adicionado: " + name;
    }

    private void DeleteGame(object sender, EventArgs e) {
        if (gameListBox.SelectedItem == null) {
            statusLabel.Text = "Selecione um jogo para excluir.";
            return;
        }
        string gameName = gameListBox.SelectedItem.ToString();
        if (MessageBox.Show("Excluir \"" + gameName + "\" da lista?", "Confirmar exclusão",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        allGames.Remove(gameName);
        SaveGames();
        UpdateList();
        statusLabel.Text = "Jogo excluído: " + gameName;
    }

    private static string SanitizeFolderName(string name) {
        char[] invalid = Path.GetInvalidFileNameChars();
        StringBuilder sb = new StringBuilder(name.Length);
        foreach (char c in name) {
            int idx = Array.IndexOf(invalid, c);
            sb.Append(idx >= 0 ? '_' : c);
        }
        return sb.ToString();
    }

    private static bool TryDeleteDir(string dir, int retries) {
        if (!Directory.Exists(dir)) return true;
        for (int i = 0; i < retries; i++) {
            try {
                Directory.Delete(dir, true);
                return true;
            } catch {
                Thread.Sleep(400);
            }
        }
        return false;
    }

    private void StartMission(object sender, EventArgs e) {
        if (spawnedProcess != null && !spawnedProcess.HasExited) {
            statusLabel.Text = "Já existe uma missão em andamento. Pare antes de iniciar outra.";
            return;
        }
        if (gameListBox.SelectedItem == null) {
            statusLabel.Text = "Selecione um jogo para iniciar.";
            return;
        }
        string gameName = gameListBox.SelectedItem.ToString();
        string exePath = null;
        if (!allGames.TryGetValue(gameName, out exePath)) {
            statusLabel.Text = "Erro: jogo não encontrado na lista.";
            return;
        }

        string exeName = Path.GetFileName(exePath);
        if (string.IsNullOrEmpty(exeName)) {
            statusLabel.Text = "Erro: executável '" + exePath + "' não tem nome de arquivo.";
            return;
        }
        string subDir = Path.GetDirectoryName(exePath);

        // sanitiza o título: aspas e chars inválidos quebrariam o argumento --ghost
        string safeName = gameName.Replace("\"", " ").Replace("\\", " ");
        foreach (char ch in Path.GetInvalidFileNameChars()) {
            if (ch != ':' && ch != '?' && ch != '<' && ch != '>' && ch != '|')
                safeName = safeName.Replace(ch, '_');
        }

        activeFakeDir = Path.Combine(DataDir, "fake_games", SanitizeFolderName(safeName));
        string targetDir = string.IsNullOrEmpty(subDir)
            ? activeFakeDir
            : Path.Combine(activeFakeDir, SanitizeFolderName(subDir));

        try {
            if (!TryDeleteDir(activeFakeDir, 3)) {
                statusLabel.Text = "Erro: não foi possível limpar a pasta anterior.";
                return;
            }
            Directory.CreateDirectory(targetDir);

            string destExe = Path.Combine(targetDir, exeName);
            File.Copy(Application.ExecutablePath, destExe, true);

            ProcessStartInfo psi = new ProcessStartInfo(destExe);
            psi.Arguments = "--ghost \"" + safeName + "\"";
            psi.WorkingDirectory = targetDir;
            spawnedProcess = Process.Start(psi);
        } catch (Exception ex) {
            statusLabel.Text = "Erro ao iniciar: " + ex.Message;
            startButton.Enabled = true;
            stopButton.Enabled = false;
            return;
        }

        statusLabel.Text = "Status: Emulando " + gameName + " (" + exeName + ")";
        startButton.Enabled = false;
        stopButton.Enabled = true;
    }

    private void StopMission(object sender, EventArgs e) {
        KillSpawned();

        string baseFakeDir = Path.Combine(DataDir, "fake_games");
        startButton.Enabled = true;
        stopButton.Enabled = false;
        statusLabel.Text = "Status: Parando…";

        // exclui a pasta em 2ª thread para não travar a interface (o Sleep da réplica não congela a UI)
        string dirToKill = baseFakeDir;
        Thread cleaner = new Thread(delegate () {
            bool ok = TryDeleteDir(dirToKill, 8);
            this.BeginInvoke(new Action(delegate () {
                statusLabel.Text = ok ? "Status: Parado"
                                      : "Status: Parado (pasta fake_games não pôde ser excluída)";
            }));
        });
        cleaner.IsBackground = true;
        cleaner.Start();
    }

    private void KillSpawned() {
        if (spawnedProcess == null) return;
        try {
            if (!spawnedProcess.HasExited) {
                spawnedProcess.Kill();
                try { spawnedProcess.WaitForExit(2000); } catch { }
            }
        } catch {
            // processo já foi destruído
        }
        spawnedProcess = null;
        activeFakeDir = null;
    }

    private void FormClosingHandler(object sender, FormClosingEventArgs e) {
        if (spawnedProcess != null) {
            try { if (!spawnedProcess.HasExited) e.Cancel = true; } catch { }
            if (e.Cancel) {
                if (MessageBox.Show("Há uma missão em andamento. Parar e fechar?",
                        "Discord Quest Completer", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }
            KillSpawned();
            string baseFakeDir = Path.Combine(DataDir, "fake_games");
            if (!TryDeleteDir(baseFakeDir, 5)) {
                e.Cancel = true;
                statusLabel.Text = "Pasta fake_games não pôde ser excluída — clique em Parar.";
                return;
            }
        }
    }

    [STAThread]
    static void Main(string[] args) {
        if (args.Length >= 2 && args[0] == "--ghost") RunGhostWindow(args[1]);
        else {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new QuestLauncher());
        }
    }

    static void RunGhostWindow(string title) {
        Form ghost = new Form {
            Text = title,
            BackColor = Color.Black,
            Size = new Size(800, 600)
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

namespace Chatbot;

public partial class Form1 : Form
{
    // Renk paleti (soft tonlar)
    private static readonly Color BgColor = Color.FromArgb(232, 240, 250);
    private static readonly Color HeaderColor = Color.FromArgb(52, 88, 140);
    private static readonly Color UserColor = Color.FromArgb(40, 90, 170);
    private static readonly Color BotColor = Color.FromArgb(30, 130, 100);
    private static readonly Color SystemColor = Color.FromArgb(120, 130, 145);
    private static readonly Color ErrorColor = Color.FromArgb(190, 60, 60);

    private readonly ChatServisi _servis = new();
    private CancellationTokenSource? _cts;

    private readonly ComboBox cmbModel = new();
    private readonly Button btnClear = new();
    private readonly Button btnSave = new();
    private readonly RichTextBox rtbChat = new();
    private readonly TextBox txtMessage = new();
    private readonly Button btnSend = new();
    private readonly Label lblStatus = new();

    public Form1()
    {
        InitializeComponent();
        BuildUi();
        FormClosing += (s, e) =>
        {
            _cts?.Cancel();
            _servis.Dispose();
        };
    }

    private void BuildUi()
    {
        Text = "LLM Sohbet Botu (Ollama)";
        ClientSize = new Size(780, 620);
        MinimumSize = new Size(620, 470);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgColor;

        // ---- Üst başlık şeridi ----
        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = HeaderColor };

        var lblTitle = new Label
        {
            Text = "🤖  Ders Asistanı",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Emoji", 15, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 16)
        };

        cmbModel.DropDownStyle = ComboBoxStyle.DropDown;
        cmbModel.Items.AddRange(new object[] { "gemma3:4b", "llama3.2:1b", "llama3.2:3b", "qwen2.5:1.5b" });
        cmbModel.Text = _servis.Model;
        cmbModel.Width = 130;
        cmbModel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        cmbModel.TextChanged += (s, e) =>
        {
            if (!string.IsNullOrWhiteSpace(cmbModel.Text))
            {
                _servis.Model = cmbModel.Text.Trim();
            }
        };

        StyleButton(btnClear, "🧹 Temizle", Color.FromArgb(255, 255, 255), HeaderColor, BtnClear_Click);
        StyleButton(btnSave, "💾 Kaydet", Color.FromArgb(255, 255, 255), HeaderColor, BtnSave_Click);
        btnClear.Size = new Size(100, 32);
        btnSave.Size = new Size(100, 32);
        btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        header.Controls.Add(lblTitle);
        header.Controls.Add(cmbModel);
        header.Controls.Add(btnClear);
        header.Controls.Add(btnSave);

        // Sağa hizalı yerleşim (form boyutuna göre)
        void LayoutHeader()
        {
            btnSave.Location = new Point(header.Width - btnSave.Width - 16, 16);
            btnClear.Location = new Point(btnSave.Left - btnClear.Width - 8, 16);
            cmbModel.Location = new Point(btnClear.Left - cmbModel.Width - 12, 19);
        }
        header.Resize += (s, e) => LayoutHeader();
        LayoutHeader();

        // ---- Sohbet alanı ----
        rtbChat.Dock = DockStyle.Fill;
        rtbChat.ReadOnly = true;
        rtbChat.BorderStyle = BorderStyle.None;
        rtbChat.BackColor = BgColor;
        rtbChat.Font = new Font("Segoe UI", 11);
        rtbChat.TabStop = false;
        rtbChat.DetectUrls = false;

        var chatHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16, 12, 16, 8),
            BackColor = BgColor
        };
        chatHost.Controls.Add(rtbChat);

        // ---- Alt mesaj alanı ----
        txtMessage.Dock = DockStyle.Fill;
        txtMessage.BorderStyle = BorderStyle.None;
        txtMessage.Font = new Font("Segoe UI", 12);
        txtMessage.BackColor = Color.White;
        txtMessage.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendCurrentAsync();
            }
        };

        var inputBox = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(12, 10, 12, 6)
        };
        inputBox.Controls.Add(txtMessage);

        StyleButton(btnSend, "Gönder ➤", UserColor, Color.White, null);
        btnSend.Dock = DockStyle.Right;
        btnSend.Width = 120;
        btnSend.Click += async (s, e) => await SendCurrentAsync();

        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(16, 6, 16, 10),
            BackColor = BgColor
        };
        bottomPanel.Controls.Add(inputBox);
        bottomPanel.Controls.Add(btnSend);

        // ---- Durum çubuğu ----
        lblStatus.Dock = DockStyle.Bottom;
        lblStatus.Height = 30;
        lblStatus.TextAlign = ContentAlignment.MiddleCenter;
        lblStatus.ForeColor = Color.White;
        lblStatus.Font = new Font("Segoe UI Emoji", 10, FontStyle.Bold);
        SetStatus("✅  Hazır", Color.FromArgb(70, 130, 180));

        // Sıra önemli: önce Fill, sonra Bottom'lar, en son Top
        Controls.Add(chatHost);
        Controls.Add(bottomPanel);
        Controls.Add(lblStatus);
        Controls.Add(header);

        AppendMessage("⚙️ Sistem", "Merhaba! Bir mesaj yazıp Enter'a basın. 👋", SystemColor, HorizontalAlignment.Center);
    }

    // Düz ve yuvarlak görünümlü buton stili
    private static void StyleButton(Button button, string text, Color back, Color fore, EventHandler? onClick)
    {
        button.Text = text;
        button.Size = new Size(110, 32);
        button.TabStop = false;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = back;
        button.ForeColor = fore;
        button.Font = new Font("Segoe UI Emoji", 10, FontStyle.Bold);
        button.Cursor = Cursors.Hand;

        if (onClick != null)
        {
            button.Click += onClick;
        }
    }

    private void SetStatus(string text, Color color)
    {
        lblStatus.Text = text;
        lblStatus.BackColor = color;
    }

    // Kullanıcı sağda, bot solda, sistem ortada görünür
    private void AppendMessage(string who, string text, Color color, HorizontalAlignment align)
    {
        rtbChat.SelectionStart = rtbChat.TextLength;
        rtbChat.SelectionLength = 0;
        rtbChat.SelectionAlignment = align;

        rtbChat.SelectionColor = color;
        rtbChat.SelectionFont = new Font("Segoe UI Emoji", 10, FontStyle.Bold);
        rtbChat.AppendText($"{who}  ·  {DateTime.Now:HH:mm}{Environment.NewLine}");

        rtbChat.SelectionAlignment = align;
        rtbChat.SelectionColor = Color.FromArgb(40, 45, 55);
        rtbChat.SelectionFont = new Font("Segoe UI", 11);
        rtbChat.AppendText(text + Environment.NewLine + Environment.NewLine);

        rtbChat.SelectionStart = rtbChat.TextLength;
        rtbChat.ScrollToCaret();
    }

    // async/await: model cevap üretirken arayüz donmaz
    private async Task SendCurrentAsync()
    {
        string text = txtMessage.Text.Trim();
        if (text.Length == 0 || !btnSend.Enabled)
        {
            return;
        }

        txtMessage.Clear();
        AppendMessage("👩‍💻 Ben", text, UserColor, HorizontalAlignment.Right);

        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        btnSend.Enabled = false;
        txtMessage.Enabled = false;
        SetStatus("⏳  Bot yazıyor...", Color.FromArgb(230, 150, 40));

        try
        {
            string answer = await _servis.SendAsync(text, _cts.Token);
            AppendMessage("🤖 Bot", answer, BotColor, HorizontalAlignment.Left);
            SetStatus("✅  Hazır", Color.FromArgb(70, 130, 180));
        }
        catch (ChatHatasi ex)
        {
            // Hata uygulamayı kapatmaz
            MessageBox.Show(ex.Message, "Sohbet Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendMessage("⚠️ Sistem", ex.Message, ErrorColor, HorizontalAlignment.Center);
            SetStatus("⚠️  Hata oluştu", ErrorColor);
        }
        catch (OperationCanceledException)
        {
            // form kapandı
        }
        finally
        {
            btnSend.Enabled = true;
            txtMessage.Enabled = true;
            txtMessage.Focus();
        }
    }

    private void BtnClear_Click(object? sender, EventArgs e)
    {
        _servis.ClearHistory();
        rtbChat.Clear();
        AppendMessage("⚙️ Sistem", "Konuşma geçmişi temizlendi. 🧹", SystemColor, HorizontalAlignment.Center);
        SetStatus("✅  Hazır", Color.FromArgb(70, 130, 180));
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (_servis.History.Count <= 1)
        {
            MessageBox.Show("Kaydedilecek sohbet yok.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"sohbet_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        try
        {
            File.WriteAllLines(dialog.FileName, _servis.ExportHistory());
            MessageBox.Show("Sohbet dosyaya kaydedildi.", "Başarılı",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Dosya kaydedilemedi: {ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
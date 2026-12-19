namespace Chatbot;

public partial class Form1 : Form
{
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
        ClientSize = new Size(760, 600);
        MinimumSize = new Size(600, 450);
        StartPosition = FormStartPosition.CenterScreen;

        // Model seçimi (isteğe bağlı geliştirme)
        cmbModel.DropDownStyle = ComboBoxStyle.DropDown;
        cmbModel.Items.AddRange(new object[] { "gemma3:4b", "llama3.2:1b", "llama3.2:3b", "qwen2.5:1.5b" });
        cmbModel.Text = _servis.Model;
        cmbModel.Width = 160;
        cmbModel.TextChanged += (s, e) =>
        {
            if (!string.IsNullOrWhiteSpace(cmbModel.Text))
            {
                _servis.Model = cmbModel.Text.Trim();
            }
        };

        ConfigureButton(btnClear, "Geçmişi Temizle", BtnClear_Click);
        ConfigureButton(btnSave, "Sohbeti Kaydet", BtnSave_Click);
        btnClear.Width = 130;
        btnSave.Width = 130;

        var topPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        topPanel.Controls.Add(new Label { Text = "Model:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        topPanel.Controls.Add(cmbModel);
        topPanel.Controls.Add(btnClear);
        topPanel.Controls.Add(btnSave);

        rtbChat.Dock = DockStyle.Fill;
        rtbChat.ReadOnly = true;
        rtbChat.BackColor = Color.White;
        rtbChat.Font = new Font("Segoe UI", 11);
        rtbChat.TabStop = false;

        txtMessage.Dock = DockStyle.Fill;
        txtMessage.Font = new Font("Segoe UI", 11);
        txtMessage.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendCurrentAsync();
            }
        };

        btnSend.Text = "Gönder";
        btnSend.Dock = DockStyle.Right;
        btnSend.Width = 110;
        btnSend.TabStop = false;
        btnSend.Click += async (s, e) => await SendCurrentAsync();

        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(8) };
        bottomPanel.Controls.Add(txtMessage);
        bottomPanel.Controls.Add(btnSend);

        lblStatus.Dock = DockStyle.Bottom;
        lblStatus.Height = 30;
        lblStatus.TextAlign = ContentAlignment.MiddleCenter;
        lblStatus.ForeColor = Color.White;
        lblStatus.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        SetStatus("● Hazır", Color.SteelBlue);

        // Sıra önemli: önce Fill, sonra Bottom'lar, en son Top
        Controls.Add(rtbChat);
        Controls.Add(bottomPanel);
        Controls.Add(lblStatus);
        Controls.Add(topPanel);

        AppendLine("Sistem", "Merhaba! Bir mesaj yazıp Enter'a basın.", Color.Gray);
    }

    private void ConfigureButton(Button button, string text, EventHandler onClick)
    {
        button.Text = text;
        button.Size = new Size(110, 32);
        button.TabStop = false;
        button.Click += onClick;
    }

    private void SetStatus(string text, Color color)
    {
        lblStatus.Text = text;
        lblStatus.BackColor = color;
    }

    private void AppendLine(string who, string text, Color color)
    {
        rtbChat.SelectionStart = rtbChat.TextLength;
        rtbChat.SelectionColor = color;
        rtbChat.SelectionFont = new Font("Segoe UI", 11, FontStyle.Bold);
        rtbChat.AppendText($"[{DateTime.Now:HH:mm}] {who}: ");
        rtbChat.SelectionFont = new Font("Segoe UI", 11);
        rtbChat.SelectionColor = Color.Black;
        rtbChat.AppendText(text + Environment.NewLine + Environment.NewLine);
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
        AppendLine("Ben", text, Color.RoyalBlue);

        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        btnSend.Enabled = false;
        txtMessage.Enabled = false;
        SetStatus("● Bot yazıyor...", Color.DarkOrange);

        try
        {
            string answer = await _servis.SendAsync(text, _cts.Token);
            AppendLine("Bot", answer, Color.SeaGreen);
            SetStatus("● Hazır", Color.SteelBlue);
        }
        catch (ChatHatasi ex)
        {
            // Hata uygulamayı kapatmaz
            MessageBox.Show(ex.Message, "Sohbet Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendLine("Sistem", ex.Message, Color.Firebrick);
            SetStatus("● Hata oluştu", Color.Firebrick);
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
        AppendLine("Sistem", "Konuşma geçmişi temizlendi.", Color.Gray);
        SetStatus("● Hazır", Color.SteelBlue);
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
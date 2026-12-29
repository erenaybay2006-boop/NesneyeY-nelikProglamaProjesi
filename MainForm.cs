using System.Text.Json;
using DrawingColor = System.Drawing.Color;

namespace ConsoleApp1;

internal sealed class MainForm : Form
{
    private readonly TextBox _nameTextBox = new();
    private readonly TextBox _nationalIdTextBox = new();
    private readonly TextBox _phoneTextBox = new();
    private readonly TextBox _searchTextBox = new();
    private readonly ComboBox _folderComboBox = new();
    private readonly ComboBox _themeComboBox = new();
    private readonly Button _customThemeButton = new();
    private readonly DataGridView _participantsGrid = new();
    private readonly Button _addParticipantButton = new();
    private readonly Button _deleteParticipantButton = new();
    private readonly Button _exportPdfButton = new();
    private readonly Label _storagePathLabel = new();
    private readonly List<Participant> _participants = new();
    private readonly ParticipantRepository _participantRepository = new();
    private readonly SettingsRepository _settingsRepository = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ConsoleApp1", "settings.json"));
    private readonly ThemeManager _themeManager = new();
    private readonly ParticipantPdfExporter _pdfExporter = new();
    private string _storageRootPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "GeziKatilimciKlasorleri");
    private string? _currentFolderPath;
    private bool _loadingFolders;
    private bool _loadingTheme;
    private bool _canEditCurrentFolder;
    private string _themeName = "Açık";
    private DrawingColor _themeBackground = DrawingColor.FromArgb(248, 250, 252);
    private DrawingColor _themeAccent = DrawingColor.FromArgb(37, 99, 235);

    public MainForm()
    {
        Text = "Gezi Katılımcı Kayıtları";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new System.Drawing.Size(800, 560);
        Size = new System.Drawing.Size(1000, 680);
        Font = new Font("Segoe UI", 10F);

        BuildLayout();
        ConfigureGrid();
        WireEvents();
        InitializeStorage();
        UpdateActionButtons();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(18)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var entryPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 12)
        };
        entryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        entryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        entryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        entryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));

        AddField(entryPanel, "Ad Soyad", _nameTextBox, 0);
        AddField(entryPanel, "T.C. Kimlik Numarası", _nationalIdTextBox, 1);
        AddField(entryPanel, "Telefon Numarası", _phoneTextBox, 2);

        _addParticipantButton.Text = "Katılımcı Ekle";
        _addParticipantButton.Dock = DockStyle.Bottom;
        _addParticipantButton.Height = 36;
        _addParticipantButton.Margin = new Padding(8, 0, 0, 0);
        _addParticipantButton.Click += (_, _) => AddParticipant();
        entryPanel.Controls.Add(_addParticipantButton, 3, 1);
        root.Controls.Add(entryPanel, 0, 0);

        var themePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 1,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 8)
        };
        themePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        themePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        themePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        themePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        themePanel.Controls.Add(new Label
        {
            Text = "Arayüz teması:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 0)
        }, 0, 0);
        _themeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _themeComboBox.Items.AddRange(new object[] { "Açık", "Koyu", "Mavi", "Yeşil", "Özel" });
        _themeComboBox.Dock = DockStyle.Top;
        themePanel.Controls.Add(_themeComboBox, 1, 0);
        _customThemeButton.Text = "Renkleri Seç";
        _customThemeButton.AutoSize = true;
        _customThemeButton.Margin = new Padding(8, 0, 0, 0);
        _customThemeButton.Visible = false;
        themePanel.Controls.Add(_customThemeButton, 2, 0);
        root.Controls.Add(themePanel, 0, 1);

        var folderPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 2,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 10)
        };
        folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderPanel.Controls.Add(new Label
        {
            Text = "Kayıt klasörü:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 0)
        }, 0, 0);
        _folderComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _folderComboBox.Dock = DockStyle.Top;
        _folderComboBox.Margin = new Padding(0, 0, 8, 0);
        folderPanel.Controls.Add(_folderComboBox, 1, 0);

        var createFolderButton = new Button
        {
            Text = "Yeni Klasör",
            AutoSize = true,
            Margin = new Padding(0, 0, 8, 0)
        };
        createFolderButton.Click += (_, _) => CreateFolder();
        folderPanel.Controls.Add(createFolderButton, 2, 0);

        var chooseLocationButton = new Button
        {
            Text = "Kayıt Konumunu Seç",
            AutoSize = true
        };
        chooseLocationButton.Click += (_, _) => ChooseStorageLocation();
        folderPanel.Controls.Add(chooseLocationButton, 3, 0);

        _storagePathLabel.AutoSize = true;
        _storagePathLabel.AutoEllipsis = true;
        _storagePathLabel.Dock = DockStyle.Fill;
        _storagePathLabel.Margin = new Padding(0, 5, 0, 0);
        folderPanel.Controls.Add(_storagePathLabel, 0, 1);
        folderPanel.SetColumnSpan(_storagePathLabel, 4);
        root.Controls.Add(folderPanel, 0, 2);

        var searchPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 10)
        };
        searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        searchPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchPanel.Controls.Add(new Label
        {
            Text = "İsim veya T.C. ile ara:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 10, 0)
        }, 0, 0);
        _searchTextBox.Dock = DockStyle.Top;
        SendMessage(_searchTextBox.Handle, 0x1501, IntPtr.Zero, "Arama metni");
        searchPanel.Controls.Add(_searchTextBox, 1, 0);
        root.Controls.Add(searchPanel, 0, 3);

        var listPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        listPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        listPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        listPanel.Controls.Add(_participantsGrid, 0, 0);

        var listActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };
        _exportPdfButton.Text = "PDF'ye Dönüştür";
        _exportPdfButton.AutoSize = true;
        _exportPdfButton.Click += (_, _) => ExportPdf();
        listActions.Controls.Add(_exportPdfButton);

        _deleteParticipantButton.Text = "Seçili Kaydı Sil";
        _deleteParticipantButton.AutoSize = true;
        _deleteParticipantButton.Margin = new Padding(0, 0, 8, 0);
        _deleteParticipantButton.Click += (_, _) => DeleteSelectedParticipant();
        listActions.Controls.Add(_deleteParticipantButton);
        listPanel.Controls.Add(listActions, 0, 1);
        root.Controls.Add(listPanel, 0, 4);
    }

    private static void AddField(TableLayoutPanel panel, string labelText, TextBox textBox, int column)
    {
        var fieldPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 0, 10, 0)
        };
        fieldPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fieldPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fieldPanel.Controls.Add(new Label
        {
            Text = labelText,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4)
        }, 0, 0);
        textBox.Dock = DockStyle.Top;
        textBox.Margin = new Padding(0);
        fieldPanel.Controls.Add(textBox, 0, 1);
        panel.Controls.Add(fieldPanel, column, 0);
    }

    private void ConfigureGrid()
    {
        _participantsGrid.Dock = DockStyle.Fill;
        _participantsGrid.AllowUserToAddRows = false;
        _participantsGrid.AllowUserToDeleteRows = false;
        _participantsGrid.ReadOnly = true;
        _participantsGrid.MultiSelect = false;
        _participantsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _participantsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _participantsGrid.RowHeadersVisible = false;
        _participantsGrid.Columns.Add("Sequence", "Sıra No");
        _participantsGrid.Columns.Add("FullName", "Ad Soyad");
        _participantsGrid.Columns.Add("NationalId", "T.C.");
        _participantsGrid.Columns.Add("Phone", "Telefon");
        _participantsGrid.Columns[0].FillWeight = 45;
        _participantsGrid.Columns[1].FillWeight = 180;
        _participantsGrid.Columns[2].FillWeight = 100;
        _participantsGrid.Columns[3].FillWeight = 100;
    }

    private void WireEvents()
    {
        _searchTextBox.TextChanged += (_, _) => RefreshGrid();
        _folderComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingFolders && _folderComboBox.SelectedItem is string folderName)
                LoadFolder(folderName);
        };
        _themeComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingTheme && _themeComboBox.SelectedItem is string themeName)
                ApplyThemePreset(themeName);
        };
        _customThemeButton.Click += (_, _) => ChooseCustomTheme();
        _participantsGrid.SelectionChanged += (_, _) => UpdateActionButtons();
        _nameTextBox.KeyDown += (_, e) => FocusNextOnEnter(e, _nationalIdTextBox);
        _nationalIdTextBox.KeyDown += (_, e) => FocusNextOnEnter(e, _phoneTextBox);
        _phoneTextBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AddParticipant();
            }
        };
    }

    private static void FocusNextOnEnter(KeyEventArgs e, Control nextControl)
    {
        if (e.KeyCode != Keys.Enter)
            return;

        e.SuppressKeyPress = true;
        nextControl.Focus();
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // MainForm
        // 
        ClientSize = new System.Drawing.Size(1032, 457);
        Name = "MainForm";
        ResumeLayout(false);

    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, string lParam);

    private void AddParticipant()
    {
        if (!_canEditCurrentFolder)
        {
            MessageBox.Show(this, "Önce kayıt yapılacak bir klasör oluşturun veya seçin.", "Klasör Seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var name = _nameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ShowValidationError("Ad Soyad alanı boş bırakılamaz.", _nameTextBox);
            return;
        }

        if (name.Any(character => !char.IsLetter(character) && !char.IsWhiteSpace(character)))
        {
            ShowValidationError("Ad Soyad yalnızca harf ve boşluk içerebilir.", _nameTextBox);
            return;
        }

        var nameParts = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length < 2)
        {
            ShowValidationError("Lütfen ad ve soyadınızı en az iki kelime olarak girin.", _nameTextBox);
            return;
        }

        var nationalId = _nationalIdTextBox.Text.Trim();
        if (nationalId.Length != 11 || !IsDigitsOnly(nationalId) || nationalId[0] == '0')
        {
            ShowValidationError("T.C. Kimlik Numarası 0 ile başlamayan, 11 haneli bir sayı olmalıdır.", _nationalIdTextBox);
            return;
        }

        if (_participants.Any(participant => participant.NationalId == nationalId))
        {
            ShowValidationError("Bu T.C. Kimlik Numarası ile daha önce kayıt yapılmış.", _nationalIdTextBox);
            return;
        }

        var phone = _phoneTextBox.Text.Trim();
        if (phone.Length != 11 || !IsDigitsOnly(phone) || !phone.StartsWith("05", StringComparison.Ordinal))
        {
            ShowValidationError("Telefon numarası 05 ile başlamalı ve 11 haneli olmalıdır.", _phoneTextBox);
            return;
        }

        var participant = new Participant(_participants.Count + 1, string.Join(" ", nameParts), nationalId, phone);
        _participants.Add(participant);
        try
        {
            SaveCurrentFolder();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _participants.Remove(participant);
            ShowStorageError(exception);
            return;
        }

        RefreshGrid();
        _nameTextBox.Clear();
        _nationalIdTextBox.Clear();
        _phoneTextBox.Clear();
        _nameTextBox.Focus();
    }

    private static bool IsDigitsOnly(string value) => value.All(character => character >= '0' && character <= '9');

    private void ShowValidationError(string message, Control control)
    {
        MessageBox.Show(this, message, "Geçersiz Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        control.Focus();
    }

    private void RefreshGrid()
    {
        var search = _searchTextBox.Text.Trim();
        _participantsGrid.Rows.Clear();

        foreach (var participant in _participants)
        {
            if (search.Length > 0 &&
                participant.FullName.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) < 0 &&
                participant.NationalId.IndexOf(search, StringComparison.Ordinal) < 0)
                continue;

            var rowIndex = _participantsGrid.Rows.Add(participant.Sequence, participant.FullName, participant.NationalId, participant.Phone);
            _participantsGrid.Rows[rowIndex].Tag = participant;
        }

        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        _addParticipantButton.Enabled = _canEditCurrentFolder;
        _exportPdfButton.Enabled = _canEditCurrentFolder;
        _deleteParticipantButton.Enabled = _canEditCurrentFolder && _participantsGrid.SelectedRows.Count > 0;
    }

    private void DeleteSelectedParticipant()
    {
        if (!_canEditCurrentFolder || _participantsGrid.SelectedRows.Count == 0 ||
            _participantsGrid.SelectedRows[0].Tag is not Participant selectedParticipant)
        {
            MessageBox.Show(this, "Silmek için tablodan bir katılımcı seçin.", "Kayıt Seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirmation = MessageBox.Show(this,
            $"{selectedParticipant.FullName} adlı katılımcının kaydı silinsin mi?",
            "Kaydı Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirmation != DialogResult.Yes)
            return;

        var previousParticipants = _participants.ToArray();
        _participants.Remove(selectedParticipant);
        for (var index = 0; index < _participants.Count; index++)
            _participants[index].Sequence = index + 1;

        try
        {
            SaveCurrentFolder();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _participants.Clear();
            _participants.AddRange(previousParticipants);
            ShowStorageError(exception);
        }

        RefreshGrid();
    }

    private void InitializeStorage()
    {
        try
        {
            var settings = _settingsRepository.Load();
            if (settings is not null && !string.IsNullOrWhiteSpace(settings.StorageRootPath))
                _storageRootPath = settings.StorageRootPath;
            if (settings is not null)
            {
                _themeName = string.IsNullOrWhiteSpace(settings.ThemeName) ? "Açık" : settings.ThemeName;
                _themeBackground = DrawingColor.FromArgb(settings.BackgroundArgb == 0 ? unchecked((int)0xFFF8FAFC) : settings.BackgroundArgb);
                _themeAccent = DrawingColor.FromArgb(settings.AccentArgb == 0 ? unchecked((int)0xFF2563EB) : settings.AccentArgb);
            }

            _loadingTheme = true;
            _themeComboBox.SelectedItem = _themeName;
            _loadingTheme = false;
            ApplyThemeColors();

            Directory.CreateDirectory(_storageRootPath);
            _storagePathLabel.Text = $"Kayıtların saklandığı ana konum: {_storageRootPath}";
            if (!_participantRepository.HasParticipantFolders(_storageRootPath))
                _participantRepository.CreateFolder(_storageRootPath, "Genel");

            ReloadFolders("Genel");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            _canEditCurrentFolder = false;
            UpdateActionButtons();
            ShowStorageError(exception);
        }
    }

    private void CreateFolder()
    {
        var folderName = PromptForFolderName();
        if (folderName is null)
            return;

        folderName = folderName.Trim();
        if (folderName.Length == 0 || folderName is "." or ".." ||
            folderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            folderName.EndsWith(" ", StringComparison.Ordinal) || folderName.EndsWith(".", StringComparison.Ordinal) ||
            !string.Equals(Path.GetFileName(folderName), folderName, StringComparison.Ordinal))
        {
            MessageBox.Show(this, "Klasör adı boş olamaz veya dosya yolu için geçersiz karakter içeremez.",
                "Geçersiz Klasör Adı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var folderPath = Path.Combine(_storageRootPath, folderName);
        if (Directory.Exists(folderPath))
        {
            MessageBox.Show(this, "Bu konumda aynı ada sahip bir klasör zaten var.", "Klasör Zaten Var",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _participantRepository.CreateFolder(_storageRootPath, folderName);
            ReloadFolders(folderName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowStorageError(exception);
        }
    }

    private string? PromptForFolderName()
    {
        using var dialog = new Form
        {
            Text = "Yeni Klasör Oluştur",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new System.Drawing.Size(390, 125)
        };

        var label = new Label { Text = "Klasör adı:", AutoSize = true, Location = new Point(12, 14) };
        var nameTextBox = new TextBox { Location = new Point(12, 40), Width = 366 };
        var createButton = new Button
        {
            Text = "Oluştur",
            DialogResult = DialogResult.OK,
            Location = new Point(204, 82),
            Size = new System.Drawing.Size(82, 30)
        };
        var cancelButton = new Button
        {
            Text = "İptal",
            DialogResult = DialogResult.Cancel,
            Location = new Point(296, 82),
            Size = new System.Drawing.Size(82, 30)
        };
        dialog.Controls.AddRange(new Control[] { label, nameTextBox, createButton, cancelButton });
        dialog.AcceptButton = createButton;
        dialog.CancelButton = cancelButton;
        nameTextBox.Focus();
        return dialog.ShowDialog(this) == DialogResult.OK ? nameTextBox.Text : null;
    }

    private void ChooseStorageLocation()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Klasörlerin ayrı ayrı saklanacağı ana konumu seçin.",
            SelectedPath = _storageRootPath,
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var previousRootPath = _storageRootPath;
        try
        {
            Directory.CreateDirectory(dialog.SelectedPath);
            _storageRootPath = dialog.SelectedPath;
            SaveSettings();
            _storagePathLabel.Text = $"Kayıtların saklandığı ana konum: {_storageRootPath}";
            ReloadFolders(null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            _storageRootPath = previousRootPath;
            _storagePathLabel.Text = $"Kayıtların saklandığı ana konum: {_storageRootPath}";
            ShowStorageError(exception);
        }
    }

    private void SaveSettings()
    {
        try
        {
            var settings = new AppSettings
            {
                StorageRootPath = _storageRootPath,
                ThemeName = _themeName,
                BackgroundArgb = _themeBackground.ToArgb(),
                AccentArgb = _themeAccent.ToArgb()
            };
            _settingsRepository.Save(settings);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            ShowStorageError(exception);
        }
    }

    private void ReloadFolders(string? preferredFolderName)
    {
        _loadingFolders = true;
        try
        {
            _folderComboBox.Items.Clear();
            var folderNames = _participantRepository.GetFolderNames(_storageRootPath);
            foreach (var folderName in folderNames)
                _folderComboBox.Items.Add(folderName);

            var selectedIndex = preferredFolderName is null
                ? -1
                : Array.FindIndex(folderNames, name => string.Equals(name, preferredFolderName, StringComparison.OrdinalIgnoreCase));
            if (selectedIndex < 0 && _folderComboBox.Items.Count > 0)
                selectedIndex = 0;
            _folderComboBox.SelectedIndex = selectedIndex;
        }
        finally
        {
            _loadingFolders = false;
        }

        if (_folderComboBox.SelectedItem is string selectedFolderName)
            LoadFolder(selectedFolderName);
        else
        {
            _currentFolderPath = null;
            _canEditCurrentFolder = false;
            _participants.Clear();
            RefreshGrid();
        }
    }

    private void LoadFolder(string folderName)
    {
        var folderPath = Path.Combine(_storageRootPath, folderName);
        _currentFolderPath = folderPath;
        _canEditCurrentFolder = false;
        _participants.Clear();

        try
        {
            _participants.AddRange(_participantRepository.LoadFolder(folderPath));
            _canEditCurrentFolder = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            ShowStorageError(exception);
        }

        _searchTextBox.Clear();
        RefreshGrid();
    }

    private void SaveCurrentFolder()
    {
        if (!_canEditCurrentFolder || _currentFolderPath is null)
            throw new InvalidOperationException("Kayıt klasörü seçili veya yazılabilir değil.");

        _participantRepository.SaveFolder(_currentFolderPath, _participants);
    }

    private void ShowStorageError(Exception exception)
    {
        MessageBox.Show(this, $"Klasör veya kayıt dosyası işlemi başarısız oldu: {exception.Message}",
            "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void ApplyThemePreset(string themeName)
    {
        _themeName = themeName;
        switch (themeName)
        {
            case "Koyu":
                _themeBackground = DrawingColor.FromArgb(30, 41, 59);
                _themeAccent = DrawingColor.FromArgb(96, 165, 250);
                break;
            case "Mavi":
                _themeBackground = DrawingColor.FromArgb(239, 246, 255);
                _themeAccent = DrawingColor.FromArgb(37, 99, 235);
                break;
            case "Yeşil":
                _themeBackground = DrawingColor.FromArgb(240, 253, 244);
                _themeAccent = DrawingColor.FromArgb(22, 163, 74);
                break;
            case "Özel":
                break;
            default:
                _themeBackground = DrawingColor.FromArgb(248, 250, 252);
                _themeAccent = DrawingColor.FromArgb(37, 99, 235);
                break;
        }

        ApplyThemeColors();
        SaveSettings();
    }

    private void ChooseCustomTheme()
    {
        using var accentDialog = new ColorDialog
        {
            Color = _themeAccent,
            FullOpen = true,
            AllowFullOpen = true
        };
        if (accentDialog.ShowDialog(this) == DialogResult.OK)
            _themeAccent = accentDialog.Color;

        using var backgroundDialog = new ColorDialog
        {
            Color = _themeBackground,
            FullOpen = true,
            AllowFullOpen = true
        };
        if (backgroundDialog.ShowDialog(this) == DialogResult.OK)
            _themeBackground = backgroundDialog.Color;

        _themeName = "Özel";
        _themeComboBox.SelectedItem = "Özel";
        ApplyThemeColors();
        SaveSettings();
    }

    private void ApplyThemeColors()
    {
        _themeManager.Apply(this, _participantsGrid, _customThemeButton, _themeName, _themeBackground, _themeAccent);
    }

    private void ExportPdf()
    {
        if (!_canEditCurrentFolder)
        {
            MessageBox.Show(this, "PDF oluşturmak için önce kayıt klasörü seçin.", "Klasör Seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Katılımcı listesini PDF olarak kaydet",
            Filter = "PDF dosyası (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            AddExtension = true,
            FileName = $"{Path.GetFileName(_currentFolderPath)}_Katilimci_Listesi.pdf"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _pdfExporter.Export(dialog.FileName, _participants.ToArray());
            MessageBox.Show(this, "PDF dosyası başarıyla kaydedildi.", "Dışa Aktarma Tamamlandı",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, $"PDF oluşturulamadı: {exception.Message}", "Dışa Aktarma Hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

   

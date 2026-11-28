using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MebKoordinatorluk.Core.Entities;
using MebKoordinatorluk.Core.Interfaces;
using MebKoordinatorluk.UI.Common;

namespace MebKoordinatorluk.UI.Views;

public class HolidaysView : UserControl
{
    private readonly ISettingRepository _settingRepo;
    private readonly IHolidayRepository _holidayRepo;
    private AppSettings _settings = new();

    private SmartDatePicker _dtpMidterm1Start = null!;
    private SmartDatePicker _dtpMidterm1End = null!;
    private SmartDatePicker _dtpMidterm2Start = null!;
    private SmartDatePicker _dtpMidterm2End = null!;

    private SmartDatePicker _dtpHolidayStart = null!;
    private SmartDatePicker _dtpHolidayEnd = null!;
    private TextBox _txtHolidayName = null!;
    private ComboBox _cmbCategory = null!;
    private DataGridView _grid = null!;
    private Label _lblCount = null!;

    public HolidaysView(ISettingRepository settingRepo, IHolidayRepository holidayRepo)
    {
        _settingRepo = settingRepo;
        _holidayRepo = holidayRepo;
        InitializeComponent();
        _ = LoadDataAsync();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UITheme.Background;
        Font = new Font("Segoe UI", 9f);

        // Header
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.White,
            Padding = new Padding(24, 14, 24, 10)
        };
        pnlHeader.Paint += (s, e) =>
        {
            using var pen = new Pen(UITheme.Border);
            e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
        };

        var lblTitle = new Label
        {
            Text = "🏖️ Tatil Kayıtları ve Resmî Tatil Takvimi",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = UITheme.Primary,
            AutoSize = true,
            Location = new Point(24, 10)
        };
        var lblSub = new Label
        {
            Text = "1. ve 2. Ara Tatil tarihleri ile resmî tatil, dinî bayram ve idari izin günlerini buradan yönetebilirsiniz.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = UITheme.TextSecondary,
            AutoSize = true,
            Location = new Point(26, 40)
        };
        pnlHeader.Controls.AddRange([lblTitle, lblSub]);

        // Body
        var pnlBody = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 16, 24, 16),
            AutoScroll = true
        };

        // 1. KART: ARA TATİLLER
        var pnlMidterm = new Panel
        {
            Location = new Point(24, 16),
            Size = new Size(860, 185),
            BackColor = Color.White,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        pnlMidterm.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(59, 130, 246), 1.5f);
            e.Graphics.DrawRectangle(pen, 0, 0, pnlMidterm.Width - 1, pnlMidterm.Height - 1);
        };

        var pnlMidtermBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = Color.FromArgb(239, 246, 255)
        };
        pnlMidtermBanner.Controls.Add(new Label
        {
            Text = "🗓️ 1. ve 2. Ara Tatil Tarihleri (Yalnızca Örgün Eğitim Muafiyeti — MESEM Aktif Kalır)",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 64, 175),
            Location = new Point(14, 8),
            AutoSize = true
        });

        var lblM1S = new Label { Text = "1. Ara Tatil Başlangıç", Location = new Point(18, 50), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        var lblM1E = new Label { Text = "1. Ara Tatil Bitiş", Location = new Point(225, 50), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        var lblM2S = new Label { Text = "2. Ara Tatil Başlangıç", Location = new Point(445, 50), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        var lblM2E = new Label { Text = "2. Ara Tatil Bitiş", Location = new Point(655, 50), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };

        _dtpMidterm1Start = new SmartDatePicker { Location = new Point(18, 72), Width = 185 };
        _dtpMidterm1End = new SmartDatePicker { Location = new Point(225, 72), Width = 185 };
        _dtpMidterm2Start = new SmartDatePicker { Location = new Point(445, 72), Width = 185 };
        _dtpMidterm2End = new SmartDatePicker { Location = new Point(655, 72), Width = 185 };

        var lblMidtermNote = new Label
        {
            Text = "ℹ️ Ara tatillerde Örgün Eğitim koordinatörlük görevleri durdurulur ve Evrak Takip'te muaf (—) sayılır. MESEM öğrencileri işletmede eğitime devam ettiği için evrakları basılmaya devam eder.",
            Location = new Point(18, 108),
            Size = new Size(620, 36),
            Font = new Font("Segoe UI", 8.2f),
            ForeColor = Color.FromArgb(100, 116, 139)
        };

        var btnSaveMidterm = new Button
        {
            Text = "💾 Ara Tatilleri Kaydet",
            Location = new Point(655, 118),
            Size = new Size(185, 36),
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSaveMidterm.FlatAppearance.BorderSize = 0;
        btnSaveMidterm.Click += BtnSaveMidterm_Click;

        pnlMidterm.Controls.AddRange([
            pnlMidtermBanner,
            lblM1S, lblM1E, lblM2S, lblM2E,
            _dtpMidterm1Start, _dtpMidterm1End, _dtpMidterm2Start, _dtpMidterm2End,
            lblMidtermNote, btnSaveMidterm
        ]);

        // 2. KART: RESMÎ TATİLLER VE DİNÎ BAYRAMLAR
        var pnlHolidays = new Panel
        {
            Location = new Point(24, 216),
            Size = new Size(860, 440),
            BackColor = Color.White,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        pnlHolidays.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(16, 185, 129), 1.5f);
            e.Graphics.DrawRectangle(pen, 0, 0, pnlHolidays.Width - 1, pnlHolidays.Height - 1);
        };

        var pnlHolidayBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = Color.FromArgb(236, 253, 245)
        };
        pnlHolidayBanner.Controls.Add(new Label
        {
            Text = "🇹🇷 Resmî Tatiller ve Dinî Bayramlar (Hem Örgün Hem MESEM İçin Geçerli)",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(4, 120, 87),
            Location = new Point(14, 8),
            AutoSize = true
        });

        _lblCount = new Label
        {
            Text = "0 Tatil Kaydı",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(5, 150, 105),
            Location = new Point(740, 10),
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        pnlHolidayBanner.Controls.Add(_lblCount);

        // Ekleme Çubuğu
        var pnlAdd = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(14, 8, 14, 8),
            BackColor = Color.FromArgb(248, 250, 252)
        };

        var lblHStart = new Label { Text = "Başlangıç Tarihi", Location = new Point(14, 8), AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
        var lblHEnd = new Label { Text = "Bitiş Tarihi (Opsiyonel)", Location = new Point(145, 8), AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
        var lblHName = new Label { Text = "Tatil / Bayram Adı", Location = new Point(285, 8), AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
        var lblHCat = new Label { Text = "Tür", Location = new Point(515, 8), AutoSize = true, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };

        _dtpHolidayStart = new SmartDatePicker { Location = new Point(14, 28), Width = 120, Value = DateTime.Today };
        _dtpHolidayEnd = new SmartDatePicker { Location = new Point(145, 28), Width = 120 };
        _dtpHolidayEnd.Clear();

        _txtHolidayName = new TextBox
        {
            Location = new Point(285, 28),
            Width = 220,
            Font = new Font("Segoe UI", 9.5f),
            PlaceholderText = "Örn: Ramazan Bayramı"
        };

        _cmbCategory = new ComboBox
        {
            Location = new Point(515, 28),
            Width = 115,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9f)
        };
        _cmbCategory.Items.AddRange(["Resmî Tatil", "Dinî Bayram", "İdari İzin"]);
        _cmbCategory.SelectedIndex = 1;

        var btnAddHoliday = new Button
        {
            Text = "➕ Ekle",
            Location = new Point(640, 27),
            Size = new Size(76, 28),
            BackColor = Color.FromArgb(16, 185, 129),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnAddHoliday.FlatAppearance.BorderSize = 0;
        btnAddHoliday.Click += BtnAddHoliday_Click;

        var btnSeedDefaults = new Button
        {
            Text = "📅 Varsayılanları Yükle",
            Location = new Point(724, 27),
            Size = new Size(124, 28),
            BackColor = Color.FromArgb(30, 58, 138),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSeedDefaults.FlatAppearance.BorderSize = 0;
        btnSeedDefaults.Click += BtnSeedDefaults_Click;

        pnlAdd.Controls.AddRange([
            lblHStart, lblHEnd, lblHName, lblHCat,
            _dtpHolidayStart, _dtpHolidayEnd, _txtHolidayName, _cmbCategory,
            btnAddHoliday, btnSeedDefaults
        ]);

        // Grid
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = 32 },
            ColumnHeadersHeight = 34,
            EnableHeadersVisualStyles = false
        };
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colIdx", HeaderText = "#", FillWeight = 7, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colDate", HeaderText = "Tarih", FillWeight = 16 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colDay", HeaderText = "Gün", FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Tatil / Bayram Adı", FillWeight = 36 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCat", HeaderText = "Tür", FillWeight = 16 });
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            Name = "colDelete",
            HeaderText = "İşlem",
            Text = "🗑️ Sil",
            UseColumnTextForButtonValue = true,
            FillWeight = 10,
            FlatStyle = FlatStyle.Flat
        });
        _grid.CellContentClick += Grid_CellContentClick;

        pnlHolidays.Controls.Add(_grid);
        pnlHolidays.Controls.Add(pnlAdd);
        pnlHolidays.Controls.Add(pnlHolidayBanner);

        pnlBody.Controls.AddRange([pnlMidterm, pnlHolidays]);

        Controls.Add(pnlBody);
        Controls.Add(pnlHeader);
    }

    public async Task LoadDataAsync()
    {
        _settings = await _settingRepo.GetAppSettingsAsync();
        if (DateTime.TryParse(_settings.FirstMidtermStartDate, out var m1s)) _dtpMidterm1Start.Value = m1s;
        if (DateTime.TryParse(_settings.FirstMidtermEndDate, out var m1e)) _dtpMidterm1End.Value = m1e;
        if (DateTime.TryParse(_settings.SecondMidtermStartDate, out var m2s)) _dtpMidterm2Start.Value = m2s;
        if (DateTime.TryParse(_settings.SecondMidtermEndDate, out var m2e)) _dtpMidterm2End.Value = m2e;

        await LoadHolidaysGridAsync();
    }

    private async Task LoadHolidaysGridAsync()
    {
        var list = (await _holidayRepo.GetAllAsync()).OrderBy(h => h.Date).ToList();
        _grid.Rows.Clear();
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        int idx = 1;
        foreach (var h in list)
        {
            int rIdx = _grid.Rows.Add(
                idx++,
                h.Date.ToString("dd.MM.yyyy"),
                h.Date.ToString("dddd", tr),
                h.Name,
                h.Category,
                "🗑️ Sil"
            );
            _grid.Rows[rIdx].Tag = h.Id;
        }
        _lblCount.Text = $"{list.Count} Tatil Kaydı";
    }

    private async void BtnSaveMidterm_Click(object? sender, EventArgs e)
    {
        if (!_dtpMidterm1Start.IsValidInput || !_dtpMidterm1End.IsValidInput ||
            !_dtpMidterm2Start.IsValidInput || !_dtpMidterm2End.IsValidInput)
        {
            MessageBox.Show("Lütfen geçerli ara tatil tarihleri giriniz (GG.AA.YYYY).", "Geçersiz Tarih", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _settings = await _settingRepo.GetAppSettingsAsync();
        _settings.FirstMidtermStartDate = _dtpMidterm1Start.Value.ToString("yyyy-MM-dd");
        _settings.FirstMidtermEndDate = _dtpMidterm1End.Value.ToString("yyyy-MM-dd");
        _settings.SecondMidtermStartDate = _dtpMidterm2Start.Value.ToString("yyyy-MM-dd");
        _settings.SecondMidtermEndDate = _dtpMidterm2End.Value.ToString("yyyy-MM-dd");

        await _settingRepo.SaveAppSettingsAsync(_settings);
        MessageBox.Show("1. ve 2. Ara Tatil tarihleri başarıyla kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async void BtnAddHoliday_Click(object? sender, EventArgs e)
    {
        if (!_dtpHolidayStart.IsValidInput || !_dtpHolidayStart.NullableValue.HasValue)
        {
            MessageBox.Show("Lütfen geçerli bir başlangıç tarihi giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!_dtpHolidayEnd.IsValidInput)
        {
            MessageBox.Show("Lütfen geçerli bir bitiş tarihi giriniz veya boş bırakınız.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string name = _txtHolidayName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Lütfen tatil veya bayram adını giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _txtHolidayName.Focus();
            return;
        }

        DateTime start = _dtpHolidayStart.NullableValue.Value.Date;
        DateTime end = _dtpHolidayEnd.NullableValue?.Date ?? start;
        if (end < start)
        {
            MessageBox.Show("Bitiş tarihi başlangıç tarihinden önce olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if ((end - start).TotalDays > 30)
        {
            MessageBox.Show("Tek seferde en fazla 30 günlük tatil aralığı eklenebilir.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string cat = _cmbCategory.SelectedItem?.ToString() ?? "Resmî Tatil";
        int totalDays = (int)(end - start).TotalDays + 1;
        for (int i = 0; i < totalDays; i++)
        {
            var dt = start.AddDays(i);
            string dayName = totalDays > 1 ? $"{name} ({i + 1}. Gün)" : name;
            await _holidayRepo.AddAsync(new PublicHoliday
            {
                Date = dt,
                Name = dayName,
                Category = cat
            });
        }

        _txtHolidayName.Clear();
        _dtpHolidayEnd.Clear();
        await LoadHolidaysGridAsync();
    }

    private async void BtnSeedDefaults_Click(object? sender, EventArgs e)
    {
        int startYear = DateTime.Today.Month >= 9 ? DateTime.Today.Year : DateTime.Today.Year - 1;
        if (DateTime.TryParse(_settings.OrgunStartDate, out var orgunStart))
        {
            startYear = orgunStart.Year;
        }

        int added = await _holidayRepo.SeedDefaultOfficialHolidaysAsync(startYear);
        await LoadHolidaysGridAsync();

        MessageBox.Show(
            added > 0
                ? $"{startYear}-{startYear + 1} eğitim yılı için {added} adet sabit resmî tatil eklendi."
                : $"{startYear}-{startYear + 1} eğitim yılı sabit resmî tatilleri zaten yüklü.",
            "Varsayılan Resmî Tatiller",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private async void Grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "colDelete") return;
        if (_grid.Rows[e.RowIndex].Tag is not int holidayId) return;

        await _holidayRepo.DeleteAsync(holidayId);
        await LoadHolidaysGridAsync();
    }
}

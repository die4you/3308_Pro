using System.Drawing;
using System.Windows.Forms;
using MebKoordinatorluk.Core.Entities;
using MebKoordinatorluk.Core.Enums;
using MebKoordinatorluk.Core.Interfaces;
using MebKoordinatorluk.UI.Common;

namespace MebKoordinatorluk.UI.Dialogs;

public class EnterpriseTransferDialog : Form
{
    private readonly Student _student;
    private readonly List<Enterprise> _enterprises;
    private readonly List<Teacher> _teachers;
    private readonly List<Student> _allStudents;
    private readonly IStudentPlacementRepository _placementRepo;
    private readonly IStudentRepository _studentRepo;

    private SmartDatePicker _dtpExitDate = null!;
    private ComboBox _cmbReason = null!;
    private ComboBox _cmbNewEnterprise = null!;
    private ComboBox _cmbNewTeacher = null!;
    private SmartDatePicker _dtpNewStartDate = null!;
    private CheckBox _chkUpdateSgk = null!;
    private DataGridView _gridHistory = null!;

    private List<Enterprise> _availableEnterprises = [];

    public bool TransferCompleted { get; private set; }

    public EnterpriseTransferDialog(
        Student student,
        List<Enterprise> enterprises,
        List<Teacher> teachers,
        List<Student> allStudents,
        IStudentPlacementRepository placementRepo,
        IStudentRepository studentRepo)
    {
        _student = student;
        _enterprises = enterprises;
        _teachers = teachers;
        _allStudents = allStudents;
        _placementRepo = placementRepo;
        _studentRepo = studentRepo;

        InitializeComponent();
        _ = LoadHistoryAsync();
    }

    private void InitializeComponent()
    {
        Text = $"🏢 İşletme Değişikliği ve Staj Tarihçesi — {_student.FullName}";
        Size = new Size(760, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(248, 250, 252);
        Font = new Font("Segoe UI", 9f);

        // 1. Üst Bilgi Kartı
        var pnlInfo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = Color.FromArgb(30, 58, 138),
            Padding = new Padding(20, 12, 20, 12)
        };
        var lblStudentTitle = new Label
        {
            Text = $"👤 {_student.FullName}  ({(_student.StudentNumber)} — {_student.Classroom})",
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(20, 12),
            AutoSize = true
        };
        string curEntText = !string.IsNullOrWhiteSpace(_student.EnterpriseName) ? _student.EnterpriseName : "Atanmamış";
        string curTeacherText = !string.IsNullOrWhiteSpace(_student.TeacherName) ? _student.TeacherName : "Atanmamış";
        var lblCurrentInfo = new Label
        {
            Text = $"Mevcut İşletme: {curEntText}   |   Koordinatör Öğretmen: {curTeacherText}",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(191, 219, 254),
            Location = new Point(22, 42),
            AutoSize = true
        };
        pnlInfo.Controls.AddRange([lblStudentTitle, lblCurrentInfo]);

        // 2. Orta Form Alanı
        var pnlForm = new Panel
        {
            Location = new Point(16, 88),
            Size = new Size(712, 255),
            BackColor = Color.White
        };
        pnlForm.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(203, 213, 225), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, pnlForm.Width - 1, pnlForm.Height - 1);
        };

        bool hasOldEnterprise = _student.EnterpriseId.HasValue && _student.EnterpriseId.Value > 0;

        // Sol: Eski İşletmeden Ayrılış
        var lblOldHeader = new Label
        {
            Text = "📤 Eski İşletmeden Ayrılış",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(180, 83, 9),
            Location = new Point(16, 12),
            AutoSize = true
        };

        var lblExitDate = new Label { Text = "Ayrılış Tarihi", Location = new Point(16, 42), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        _dtpExitDate = new SmartDatePicker
        {
            Location = new Point(16, 62),
            Width = 145,
            Value = DateTime.Today,
            Enabled = hasOldEnterprise
        };

        var lblReason = new Label { Text = "Ayrılış Nedeni", Location = new Point(175, 42), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        _cmbReason = new ComboBox
        {
            Location = new Point(175, 62),
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Enabled = hasOldEnterprise
        };
        _cmbReason.Items.AddRange(["İşletme Değişikliği", "İşletme Kapandı", "Öğrenci Talebi", "İşletme Talebi", "Diğer"]);
        _cmbReason.SelectedIndex = 0;

        // Sağ: Yeni İşletmeye Geçiş
        var lblNewHeader = new Label
        {
            Text = "📥 Yeni İşletmeye Yerleştirme",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(4, 120, 87),
            Location = new Point(365, 12),
            AutoSize = true
        };

        var lblNewEnt = new Label { Text = "Yeni İşletme", Location = new Point(365, 42), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        _cmbNewEnterprise = new ComboBox
        {
            Location = new Point(365, 62),
            Width = 330,
            DropDownStyle = ComboBoxStyle.DropDownList
        };

        _availableEnterprises = _enterprises
            .Where(e => !_student.EnterpriseId.HasValue || e.Id != _student.EnterpriseId.Value)
            .OrderBy(e => e.Name)
            .ToList();

        foreach (var ent in _availableEnterprises)
        {
            int occ = _allStudents.Count(st => st.IsActive && st.EnterpriseId == ent.Id);
            _cmbNewEnterprise.Items.Add($"{ent.Name} ({occ}/{ent.Capacity})");
        }
        if (_cmbNewEnterprise.Items.Count > 0) _cmbNewEnterprise.SelectedIndex = 0;

        var lblNewTeacher = new Label { Text = "Yeni Koordinatör Öğretmen", Location = new Point(16, 102), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        _cmbNewTeacher = new ComboBox
        {
            Location = new Point(16, 122),
            Width = 329,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbNewTeacher.Items.Add("(Atanmamış)");
        foreach (var t in _teachers.OrderBy(x => x.FullName))
        {
            _cmbNewTeacher.Items.Add(t.FullName);
        }
        _cmbNewTeacher.SelectedIndex = 0;

        _cmbNewEnterprise.SelectedIndexChanged += (s, e) => SyncTeacherWithSelectedEnterprise();
        SyncTeacherWithSelectedEnterprise();

        var lblNewStart = new Label { Text = "Yeni Başlangıç Tarihi", Location = new Point(365, 102), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
        _dtpNewStartDate = new SmartDatePicker
        {
            Location = new Point(365, 122),
            Width = 155,
            Value = DateTime.Today
        };

        _chkUpdateSgk = new CheckBox
        {
            Text = "Öğrencinin SGK İşe Giriş tarihini yeni başlangıç tarihi olarak güncelle (SGK Çıkış alanını temizle)",
            Location = new Point(16, 165),
            Width = 680,
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 64, 175),
            Checked = _student.SgkEntryDate.HasValue
        };

        var btnCancel = new Button
        {
            Text = "İptal",
            Location = new Point(495, 205),
            Size = new Size(90, 34),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(51, 65, 85),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        var btnSave = new Button
        {
            Text = "💾 Değişikliği Kaydet",
            Location = new Point(595, 205),
            Size = new Size(100, 34),
            BackColor = Color.FromArgb(16, 185, 129),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSave.Width = 150;
        btnSave.Location = new Point(545, 205);
        btnCancel.Location = new Point(445, 205);
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += BtnSave_Click;

        pnlForm.Controls.AddRange([
            lblOldHeader, lblExitDate, _dtpExitDate, lblReason, _cmbReason,
            lblNewHeader, lblNewEnt, _cmbNewEnterprise,
            lblNewTeacher, _cmbNewTeacher, lblNewStart, _dtpNewStartDate,
            _chkUpdateSgk, btnCancel, btnSave
        ]);

        // 3. Alt Bölüm: İşletme Geçmişi Tablosu
        var lblHistoryTitle = new Label
        {
            Text = "📜 Öğrencinin İşletme Değişiklik Tarihçesi",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            Location = new Point(16, 355),
            AutoSize = true
        };

        _gridHistory = new DataGridView
        {
            Location = new Point(16, 380),
            Size = new Size(712, 185),
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowTemplate = { Height = 28 },
            ColumnHeadersHeight = 30,
            EnableHeadersVisualStyles = false
        };
        _gridHistory.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(30, 41, 59),
            Font = new Font("Segoe UI", 8.2f, FontStyle.Bold)
        };
        _gridHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStart", HeaderText = "Başlangıç", FillWeight = 13 });
        _gridHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colEnd", HeaderText = "Bitiş / Ayrılış", FillWeight = 13 });
        _gridHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colEnt", HeaderText = "İşletme Adı", FillWeight = 26 });
        _gridHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTeacher", HeaderText = "Koordinatör Öğretmen", FillWeight = 22 });
        _gridHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = "Durum", FillWeight = 11 });
        _gridHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "colReason", HeaderText = "Ayrılış Nedeni", FillWeight = 15 });

        Controls.AddRange([pnlInfo, pnlForm, lblHistoryTitle, _gridHistory]);
    }

    private void SyncTeacherWithSelectedEnterprise()
    {
        if (_cmbNewEnterprise.SelectedIndex < 0 || _cmbNewEnterprise.SelectedIndex >= _availableEnterprises.Count) return;
        var ent = _availableEnterprises[_cmbNewEnterprise.SelectedIndex];
        if (ent.TeacherId.HasValue)
        {
            var t = _teachers.FirstOrDefault(x => x.Id == ent.TeacherId.Value);
            if (t != null)
            {
                int idx = _cmbNewTeacher.Items.IndexOf(t.FullName);
                if (idx >= 0)
                {
                    _cmbNewTeacher.SelectedIndex = idx;
                    return;
                }
            }
        }
    }

    private async Task LoadHistoryAsync()
    {
        var list = (await _placementRepo.GetByStudentIdAsync(_student.Id)).ToList();
        _gridHistory.Rows.Clear();
        foreach (var p in list)
        {
            string statusText = p.Status == PlacementStatus.Aktif ? "Aktif" : (p.Status == PlacementStatus.Tamamlandi ? "Ayrıldı" : "İptal");
            _gridHistory.Rows.Add(
                p.StartDate.ToString("dd.MM.yyyy"),
                p.Status == PlacementStatus.Aktif ? "Devam Ediyor" : p.EndDate.ToString("dd.MM.yyyy"),
                p.EnterpriseName ?? "-",
                !string.IsNullOrWhiteSpace(p.TeacherName) ? p.TeacherName : "-",
                statusText,
                p.SeparationReason ?? "-"
            );
        }
    }

    private async void BtnSave_Click(object? sender, EventArgs e)
    {
        if (_cmbNewEnterprise.SelectedIndex < 0 || _cmbNewEnterprise.SelectedIndex >= _availableEnterprises.Count)
        {
            MessageBox.Show("Lütfen geçeceği yeni işletmeyi seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!_dtpNewStartDate.IsValidInput || !_dtpNewStartDate.NullableValue.HasValue)
        {
            MessageBox.Show("Lütfen geçerli bir yeni başlangıç tarihi giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bool hasOldEnterprise = _student.EnterpriseId.HasValue && _student.EnterpriseId.Value > 0;
        if (hasOldEnterprise && (!_dtpExitDate.IsValidInput || !_dtpExitDate.NullableValue.HasValue))
        {
            MessageBox.Show("Lütfen geçerli bir ayrılış tarihi giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var newEnt = _availableEnterprises[_cmbNewEnterprise.SelectedIndex];
        DateTime newStart = _dtpNewStartDate.NullableValue.Value.Date;
        DateTime exitDate = _dtpExitDate.NullableValue?.Date ?? newStart;
        string reason = _cmbReason.SelectedItem?.ToString() ?? "İşletme Değişikliği";

        Teacher? newTeacher = null;
        if (_cmbNewTeacher.SelectedIndex > 0)
        {
            string tName = _cmbNewTeacher.SelectedItem?.ToString() ?? "";
            newTeacher = _teachers.FirstOrDefault(t => string.Equals(t.FullName, tName, StringComparison.OrdinalIgnoreCase));
        }

        var existingPlacements = (await _placementRepo.GetByStudentIdAsync(_student.Id)).ToList();

        // 1. Eski işletme kaydını kapat veya tarihçeye ekle
        if (hasOldEnterprise)
        {
            var activeOld = existingPlacements.FirstOrDefault(p => p.EnterpriseId == _student.EnterpriseId!.Value && p.Status == PlacementStatus.Aktif);
            if (activeOld != null)
            {
                activeOld.EndDate = exitDate;
                activeOld.Status = PlacementStatus.Tamamlandi;
                activeOld.SeparationReason = reason;
                if (!activeOld.TeacherId.HasValue && _student.TeacherId.HasValue)
                {
                    activeOld.TeacherId = _student.TeacherId;
                    activeOld.TeacherName = _student.TeacherName;
                }
                await _placementRepo.UpdateAsync(activeOld);
            }
            else
            {
                DateTime oldStart = _student.SgkEntryDate?.Date ?? new DateTime(newStart.Month >= 9 ? newStart.Year : newStart.Year - 1, 9, 9);
                if (oldStart > exitDate) oldStart = exitDate;
                await _placementRepo.AddAsync(new StudentPlacement
                {
                    AcademicYearId = 0,
                    StudentId = _student.Id,
                    EnterpriseId = _student.EnterpriseId!.Value,
                    TeacherId = _student.TeacherId,
                    TeacherName = _student.TeacherName,
                    StartDate = oldStart,
                    EndDate = exitDate,
                    InternshipDays = _student.InternshipDays,
                    DutyDays = _student.DutyDays,
                    SeparationReason = reason,
                    Status = PlacementStatus.Tamamlandi
                });
            }
        }

        // 2. Yeni işletme için aktif placement kaydı oluştur
        int acadEndYear = newStart.Month >= 9 ? newStart.Year + 1 : newStart.Year;
        await _placementRepo.AddAsync(new StudentPlacement
        {
            AcademicYearId = 0,
            StudentId = _student.Id,
            EnterpriseId = newEnt.Id,
            TeacherId = newTeacher?.Id,
            TeacherName = newTeacher?.FullName,
            StartDate = newStart,
            EndDate = new DateTime(acadEndYear, 6, 30),
            InternshipDays = !string.IsNullOrWhiteSpace(newEnt.ActiveDays) ? newEnt.ActiveDays : _student.InternshipDays,
            DutyDays = _student.DutyDays,
            Status = PlacementStatus.Aktif
        });

        // 3. Öğrencinin güncel bilgilerini güncelle
        _student.EnterpriseId = newEnt.Id;
        _student.EnterpriseName = newEnt.Name;
        _student.TeacherId = newTeacher?.Id;
        _student.TeacherName = newTeacher?.FullName;
        if (!string.IsNullOrWhiteSpace(newEnt.ActiveDays))
            _student.InternshipDays = newEnt.ActiveDays;

        if (_chkUpdateSgk.Checked)
        {
            _student.SgkEntryDate = newStart;
            _student.SgkExitDate = null;
        }

        await _studentRepo.UpdateAsync(_student);

        TransferCompleted = true;
        MessageBox.Show(
            $"{_student.FullName} adlı öğrencinin işletmesi '{newEnt.Name}' olarak güncellendi ve eski işletme bilgileri tarihçeye kaydedildi.",
            "İşletme Değişikliği Tamamlandı",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        DialogResult = DialogResult.OK;
        Close();
    }
}

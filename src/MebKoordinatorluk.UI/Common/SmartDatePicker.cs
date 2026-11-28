using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace MebKoordinatorluk.UI.Common;

/// <summary>
/// Klavyeden soldan sağa akıcı tarih girişi (00.00.0000 maskesi) ve
/// isteğe bağlı açılır takvim seçimi sunan modern tarih kontrolü.
/// </summary>
public class SmartDatePicker : UserControl
{
    private readonly MaskedTextBox _txtDate;
    private readonly Button _btnCalendar;
    private DateTime? _lastCommittedValue;
    private bool _suppressEvents;

    public event EventHandler? ValueChanged;

    public SmartDatePicker()
    {
        Height = 25;
        Width = 130;
        MinimumSize = new Size(105, 22);
        BackColor = Color.White;
        Padding = new Padding(1);

        _txtDate = new MaskedTextBox
        {
            Mask = @"00\.00\.0000",
            Culture = CultureInfo.InvariantCulture,
            PromptChar = '_',
            InsertKeyMode = InsertKeyMode.Overwrite,
            ResetOnPrompt = false,
            ResetOnSpace = false,
            SkipLiterals = true,
            TextMaskFormat = MaskFormat.IncludeLiterals,
            CutCopyMaskFormat = MaskFormat.IncludeLiterals,
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            BackColor = Color.White,
            Margin = new Padding(4, 3, 0, 0)
        };

        var txtHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(5, 3, 2, 2)
        };
        txtHost.Controls.Add(_txtDate);

        _btnCalendar = new Button
        {
            Dock = DockStyle.Right,
            Width = 24,
            Text = "📅",
            Font = new Font("Segoe UI", 8.5f),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(248, 250, 252),
            ForeColor = Color.FromArgb(71, 85, 105),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        _btnCalendar.FlatAppearance.BorderSize = 0;
        _btnCalendar.FlatAppearance.MouseOverBackColor = Color.FromArgb(226, 232, 240);

        Controls.Add(txtHost);
        Controls.Add(_btnCalendar);

        // Kenarlık çizimi
        Paint += (s, e) =>
        {
            var borderColor = _txtDate.Focused
                ? Color.FromArgb(59, 130, 246)
                : Color.FromArgb(203, 213, 225);
            using var pen = new Pen(borderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        };

        _txtDate.GotFocus += (s, e) => Invalidate();
        _txtDate.LostFocus += (s, e) => Invalidate();

        // Boş alana tıklandığında imleci en başa (gün kısmına) al
        _txtDate.Click += (s, e) =>
        {
            if (!_txtDate.Text.Any(char.IsDigit))
                _txtDate.SelectionStart = 0;
        };

        // Tab ile girildiğinde hızlı düzenleme için tümünü seç
        _txtDate.Enter += (s, e) =>
        {
            BeginInvoke(() =>
            {
                if (!_txtDate.Text.Any(char.IsDigit))
                    _txtDate.SelectionStart = 0;
                else
                    _txtDate.SelectAll();
            });
        };

        _txtDate.TextChanged += OnMaskedTextChanged;
        _btnCalendar.Click += OnCalendarButtonClick;

        EnabledChanged += (s, e) =>
        {
            var bg = Enabled ? Color.White : Color.FromArgb(241, 245, 249);
            _txtDate.Enabled = Enabled;
            _txtDate.BackColor = bg;
            txtHost.BackColor = bg;
            BackColor = bg;
            _btnCalendar.Enabled = Enabled;
            Invalidate();
        };
    }

    [AllowNull]
    public override Font Font
    {
        get => base.Font;
        set
        {
            base.Font = value;
            if (_txtDate != null && value != null)
                _txtDate.Font = value;
        }
    }

    /// <summary>
    /// Geçerli tarihi döndürür; alan boş veya eksikse null döner.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? NullableValue
    {
        get
        {
            if (!_txtDate.MaskCompleted) return null;
            if (DateTime.TryParseExact(_txtDate.Text, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt.Date;
            return null;
        }
        set
        {
            _suppressEvents = true;
            try
            {
                if (value.HasValue)
                {
                    _txtDate.Text = value.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                }
                else
                {
                    _txtDate.Text = string.Empty;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            if (_lastCommittedValue != value?.Date)
            {
                _lastCommittedValue = value?.Date;
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Boş olmayan tarih alanları için DateTime uyumluluğu sağlar (boşsa bugünü döndürür).
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Value
    {
        get => NullableValue ?? DateTime.Today;
        set => NullableValue = value;
    }

    /// <summary>
    /// Kullanıcı hiç rakam girmemişse (boşsa) veya geçerli tam bir tarih girmişse true döner.
    /// Yarım bırakılmış veya geçersiz (örn. 32.13.2026) tarihlerde false döner.
    /// </summary>
    [Browsable(false)]
    public bool IsValidInput
    {
        get
        {
            bool hasAnyDigit = _txtDate.Text.Any(char.IsDigit);
            if (!hasAnyDigit) return true;
            return NullableValue.HasValue;
        }
    }

    public void Clear()
    {
        NullableValue = null;
    }

    private void OnMaskedTextChanged(object? sender, EventArgs e)
    {
        if (_suppressEvents) return;

        var current = NullableValue;
        if (current != _lastCommittedValue)
        {
            _lastCommittedValue = current;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnCalendarButtonClick(object? sender, EventArgs e)
    {
        var cal = new MonthCalendar
        {
            MaxSelectionCount = 1,
            ShowToday = true,
            ShowTodayCircle = true
        };

        var initDate = NullableValue ?? DateTime.Today;
        if (initDate < cal.MinDate) initDate = cal.MinDate;
        if (initDate > cal.MaxDate) initDate = cal.MaxDate;
        cal.SetDate(initDate);

        var host = new ToolStripControlHost(cal)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        var dropDown = new ToolStripDropDown
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        dropDown.Items.Add(host);

        cal.DateSelected += (cs, ce) =>
        {
            NullableValue = ce.Start.Date;
            dropDown.Close();
            _txtDate.Focus();
        };

        dropDown.Show(this, new Point(0, Height));
    }
}

using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using VehicleServiceCenter.Forms;

namespace VehicleServiceCenter;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LoginForm());
    }
}

/// <summary>
/// Holds information about the currently authenticated administrator.
/// </summary>
public static class AppSession
{
    public static int AdminID { get; set; }
    public static string Username { get; set; } = string.Empty;
    public static string FullName { get; set; } = string.Empty;

    public static void Clear()
    {
        AdminID = 0;
        Username = string.Empty;
        FullName = string.Empty;
    }
}

/// <summary>
/// Centralized flat UI design palette, typography, and control styling helpers.
/// </summary>
public static class UiTheme
{
    // Color Palette
    public static readonly Color SidebarBg = Color.FromArgb(30, 41, 59);        // #1E293B
    public static readonly Color SidebarDarker = Color.FromArgb(15, 23, 42);    // #0F172A
    public static readonly Color SidebarHover = Color.FromArgb(51, 65, 85);     // #334155
    public static readonly Color SidebarText = Color.FromArgb(203, 213, 225);   // #CBD5E1
    public static readonly Color CanvasBg = Color.FromArgb(241, 245, 249);      // #F1F5F9
    public static readonly Color CardBg = Color.White;                          // #FFFFFF
    public static readonly Color BorderColor = Color.FromArgb(226, 232, 240);   // #E2E8F0
    public static readonly Color InputBorder = Color.FromArgb(203, 213, 225);   // #CBD5E1

    public static readonly Color Primary = Color.FromArgb(37, 99, 235);         // #2563EB
    public static readonly Color PrimaryHover = Color.FromArgb(29, 78, 216);    // #1D4ED8
    public static readonly Color Secondary = Color.FromArgb(71, 85, 105);       // #475569
    public static readonly Color Success = Color.FromArgb(16, 185, 129);        // #10B981
    public static readonly Color SuccessDark = Color.FromArgb(5, 150, 105);     // #059669
    public static readonly Color Warning = Color.FromArgb(245, 158, 11);        // #F59E0B
    public static readonly Color WarningBg = Color.FromArgb(255, 237, 213);     // #FFEDD5
    public static readonly Color WarningText = Color.FromArgb(154, 52, 18);     // #9A3412
    public static readonly Color Danger = Color.FromArgb(239, 68, 68);          // #EF4444
    public static readonly Color DangerBg = Color.FromArgb(254, 226, 226);      // #FEE2E2
    public static readonly Color DangerText = Color.FromArgb(153, 27, 27);      // #991B1B
    public static readonly Color InfoBg = Color.FromArgb(219, 234, 254);        // #DBEAFE
    public static readonly Color InfoText = Color.FromArgb(30, 64, 175);        // #1E40AF
    public static readonly Color SuccessBg = Color.FromArgb(209, 250, 229);     // #D1FAE5
    public static readonly Color SuccessText = Color.FromArgb(6, 95, 70);       // #065F46

    public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);      // #0F172A
    public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);     // #64748B
    public static readonly Color AltRowBg = Color.FromArgb(248, 250, 252);      // #F8FAFC
    public static readonly Color SelectionBg = Color.FromArgb(219, 234, 254);   // #DBEAFE

    // Typography
    public static readonly Font PageTitleFont = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font SectionTitleFont = new("Segoe UI", 11f, FontStyle.Bold);
    public static readonly Font LabelFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font LabelBoldFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font ButtonFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font GridFont = new("Segoe UI", 9.25f, FontStyle.Regular);
    public static readonly Font GridHeaderFont = new("Segoe UI", 9.25f, FontStyle.Bold);
    public static readonly Font KpiValueFont = new("Segoe UI", 19f, FontStyle.Bold);
    public static readonly Font KpiLabelFont = new("Segoe UI", 9f, FontStyle.Regular);

    public static readonly CultureInfo InrCulture = new("en-IN");

    public static string FormatCurrency(decimal amount) =>
        $"₹{amount.ToString("N2", InrCulture)}";

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return true; // optional field
        return Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }

    public static Button CreateButton(string text, Color backColor, Color? foreColor = null, int width = 110, int height = 34)
    {
        var btn = new Button
        {
            Text = text,
            BackColor = backColor,
            ForeColor = foreColor ?? Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = ButtonFont,
            Size = new Size(width, height),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(0, 0, 8, 0)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(backColor, 0.08f);
        btn.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(backColor, 0.16f);
        return btn;
    }

    public static Panel CreateCard(Padding? padding = null)
    {
        var panel = new Panel
        {
            BackColor = CardBg,
            Padding = padding ?? new Padding(16),
            BorderStyle = BorderStyle.None
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(BorderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    public static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        Font = LabelBoldFont,
        ForeColor = TextPrimary,
        AutoSize = true,
        Margin = new Padding(0, 0, 0, 4)
    };

    public static TextBox CreateTextBox(bool multiline = false, int height = 28) => new()
    {
        Font = LabelFont,
        ForeColor = TextPrimary,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        Multiline = multiline,
        Height = height
    };

    public static ComboBox CreateComboBox(ComboBoxStyle style = ComboBoxStyle.DropDownList) => new()
    {
        Font = LabelFont,
        ForeColor = TextPrimary,
        BackColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        DropDownStyle = style
    };

    public static void StyleDataGridView(DataGridView grid)
    {
        grid.BackgroundColor = CardBg;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = BorderColor;
        grid.EnableHeadersVisualStyles = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeight = 38;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.RowTemplate.Height = 34;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SidebarBg,
            ForeColor = Color.White,
            Font = GridHeaderFont,
            SelectionBackColor = SidebarBg,
            SelectionForeColor = Color.White,
            Padding = new Padding(6, 0, 6, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = CardBg,
            ForeColor = TextPrimary,
            Font = GridFont,
            SelectionBackColor = SelectionBg,
            SelectionForeColor = TextPrimary,
            Padding = new Padding(6, 2, 6, 2),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AltRowBg,
            ForeColor = TextPrimary,
            Font = GridFont,
            SelectionBackColor = SelectionBg,
            SelectionForeColor = TextPrimary,
            Padding = new Padding(6, 2, 6, 2),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
    }

    public static Panel CreateKpiCard(string title, string value, string subtitle, Color accentColor, out Label valueLabel, out Label subtitleLabel)
    {
        var card = new Panel
        {
            BackColor = CardBg,
            Margin = new Padding(6),
            Padding = new Padding(16, 12, 16, 12),
            MinimumSize = new Size(160, 108)
        };
        card.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var borderPen = new Pen(BorderColor, 1);
            e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            using var accentBrush = new SolidBrush(accentColor);
            e.Graphics.FillRectangle(accentBrush, 0, 0, 5, card.Height);
        };

        var titleLbl = new Label
        {
            Text = title.ToUpperInvariant(),
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
            ForeColor = TextMuted,
            Location = new Point(16, 14),
            AutoSize = true
        };

        valueLabel = new Label
        {
            Text = value,
            Font = KpiValueFont,
            ForeColor = TextPrimary,
            Location = new Point(14, 36),
            AutoSize = true
        };

        subtitleLabel = new Label
        {
            Text = subtitle,
            Font = new Font("Segoe UI", 8.25f, FontStyle.Regular),
            ForeColor = accentColor,
            Location = new Point(16, 78),
            AutoSize = true
        };

        card.Controls.Add(titleLbl);
        card.Controls.Add(valueLabel);
        card.Controls.Add(subtitleLabel);
        return card;
    }

    public static void ShowInfo(string message, string title = "Success") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void ShowWarning(string message, string title = "Validation") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void ShowError(string message, string title = "Error") =>
        MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static bool Confirm(string message, string title = "Confirm Action") =>
        MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static void ConfigureModuleHeader(Panel host, string title, string subtitle)
    {
        host.BackColor = CardBg;
        host.Height = 68;
        host.Dock = DockStyle.Top;
        host.Paint += (_, e) =>
        {
            using var pen = new Pen(BorderColor, 1);
            e.Graphics.DrawLine(pen, 0, host.Height - 1, host.Width, host.Height - 1);
        };

        var titleLbl = new Label
        {
            Text = title,
            Font = PageTitleFont,
            ForeColor = TextPrimary,
            Location = new Point(22, 10),
            AutoSize = true
        };

        var subLbl = new Label
        {
            Text = subtitle,
            Font = LabelFont,
            ForeColor = TextMuted,
            Location = new Point(24, 40),
            AutoSize = true
        };

        host.Controls.Add(titleLbl);
        host.Controls.Add(subLbl);
    }
}

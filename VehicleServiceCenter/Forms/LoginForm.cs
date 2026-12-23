using System.Data;
using System.Drawing.Drawing2D;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class LoginForm : Form
{
    private readonly TextBox _txtUsername;
    private readonly TextBox _txtPassword;
    private readonly CheckBox _chkShowPassword;
    private readonly Button _btnLogin;
    private readonly Button _btnTestDb;
    private readonly Label _lblStatus;

    public LoginForm()
    {
        Text = "Vehicle Service Center — Admin Login";
        Size = new Size(860, 510);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = UiTheme.CardBg;
        Font = UiTheme.LabelFont;

        // Left branded panel
        var brandPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 350,
            BackColor = UiTheme.SidebarBg
        };
        brandPanel.Paint += DrawBrandPanel;

        var lblBrand = new Label
        {
            Text = "AutoCare Pro",
            Font = new Font("Segoe UI", 22f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(36, 148),
            AutoSize = true,
            BackColor = Color.Transparent
        };

        var lblBrandSub = new Label
        {
            Text = "Vehicle Service Center\nManagement System",
            Font = new Font("Segoe UI", 12f, FontStyle.Regular),
            ForeColor = UiTheme.SidebarText,
            Location = new Point(38, 194),
            AutoSize = true,
            BackColor = Color.Transparent
        };

        var lblFeatures = new Label
        {
            Text = "✓  Customers, Vehicles & Job Cards\n✓  Mechanics & Service Catalog\n✓  Inventory & Low-Stock Alerts\n✓  Transactional Billing & Invoices\n✓  Revenue Analytics & Reports",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
            ForeColor = Color.FromArgb(148, 163, 184),
            Location = new Point(38, 278),
            Size = new Size(280, 130),
            BackColor = Color.Transparent
        };

        var lblFooter = new Label
        {
            Text = "Powered by .NET WinForms & SQL Server",
            Font = new Font("Segoe UI", 8.25f, FontStyle.Regular),
            ForeColor = Color.FromArgb(100, 116, 139),
            Location = new Point(38, 434),
            AutoSize = true,
            BackColor = Color.Transparent
        };

        brandPanel.Controls.AddRange([lblBrand, lblBrandSub, lblFeatures, lblFooter]);

        // Right login form panel
        var loginPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(48, 44, 48, 36)
        };

        var lblTitle = new Label
        {
            Text = "Administrator Sign In",
            Font = new Font("Segoe UI", 17f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(48, 52),
            AutoSize = true
        };

        var lblSubtitle = new Label
        {
            Text = "Sign in to manage service operations, inventory, and billing.",
            Font = UiTheme.LabelFont,
            ForeColor = UiTheme.TextMuted,
            Location = new Point(50, 86),
            AutoSize = true
        };

        var lblUser = UiTheme.CreateFieldLabel("Username");
        lblUser.Location = new Point(50, 138);

        _txtUsername = UiTheme.CreateTextBox(height: 34);
        _txtUsername.Font = new Font("Segoe UI", 11f);
        _txtUsername.Location = new Point(50, 162);
        _txtUsername.Width = 406;
        _txtUsername.Text = "admin";

        var lblPass = UiTheme.CreateFieldLabel("Password");
        lblPass.Location = new Point(50, 212);

        _txtPassword = UiTheme.CreateTextBox(height: 34);
        _txtPassword.Font = new Font("Segoe UI", 11f);
        _txtPassword.UseSystemPasswordChar = true;
        _txtPassword.Location = new Point(50, 236);
        _txtPassword.Width = 406;

        _chkShowPassword = new CheckBox
        {
            Text = "Show password",
            Font = new Font("Segoe UI", 9f),
            ForeColor = UiTheme.TextMuted,
            Location = new Point(50, 276),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
        _chkShowPassword.CheckedChanged += (_, _) =>
            _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        _btnLogin = UiTheme.CreateButton("Sign In", UiTheme.Primary, Color.White, width: 406, height: 42);
        _btnLogin.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _btnLogin.Location = new Point(50, 314);
        _btnLogin.Click += BtnLogin_Click;

        _btnTestDb = UiTheme.CreateButton("Test DB Connection", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 170, height: 32);
        _btnTestDb.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        _btnTestDb.Location = new Point(50, 370);
        _btnTestDb.Click += BtnTestDb_Click;

        var lblHint = new Label
        {
            Text = "Default login: admin / admin123",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            ForeColor = UiTheme.TextMuted,
            Location = new Point(256, 378),
            AutoSize = true
        };

        _lblStatus = new Label
        {
            Text = string.Empty,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
            ForeColor = UiTheme.Danger,
            Location = new Point(50, 412),
            Size = new Size(406, 48)
        };

        loginPanel.Controls.AddRange([
            lblTitle, lblSubtitle, lblUser, _txtUsername, lblPass, _txtPassword,
            _chkShowPassword, _btnLogin, _btnTestDb, lblHint, _lblStatus
        ]);

        Controls.Add(loginPanel);
        Controls.Add(brandPanel);

        AcceptButton = _btnLogin;
    }

    private static void DrawBrandPanel(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Subtle diagonal accent gradient
        using var grad = new LinearGradientBrush(
            new Rectangle(0, 0, 350, 510),
            Color.FromArgb(30, 41, 59),
            Color.FromArgb(15, 23, 42),
            45f);
        g.FillRectangle(grad, 0, 0, 350, 510);

        // Top accent bar
        using var accent = new SolidBrush(UiTheme.Primary);
        g.FillRectangle(accent, 0, 0, 350, 6);

        // Emblem circle with minimal car/gear mark
        var badgeRect = new Rectangle(38, 62, 68, 68);
        using var badgeBrush = new SolidBrush(UiTheme.Primary);
        g.FillEllipse(badgeBrush, badgeRect);

        using var ringPen = new Pen(Color.White, 3.2f);
        g.DrawEllipse(ringPen, 54, 78, 36, 36);
        using var innerBrush = new SolidBrush(Color.White);
        g.FillEllipse(innerBrush, 66, 90, 12, 12);

        // 8 subtle gear spokes
        using var spokePen = new Pen(Color.White, 4f);
        int cx = 72, cy = 96;
        for (int i = 0; i < 8; i++)
        {
            double angle = i * Math.PI / 4.0;
            int x1 = cx + (int)(Math.Cos(angle) * 16);
            int y1 = cy + (int)(Math.Sin(angle) * 16);
            int x2 = cx + (int)(Math.Cos(angle) * 23);
            int y2 = cy + (int)(Math.Sin(angle) * 23);
            g.DrawLine(spokePen, x1, y1, x2, y2);
        }
    }

    private void BtnTestDb_Click(object? sender, EventArgs e)
    {
        SetBusy(true, "Checking SQL Server connection...");
        try
        {
            bool ok = DatabaseConnection.TestConnection(out string msg);
            _lblStatus.ForeColor = ok ? UiTheme.SuccessDark : UiTheme.Danger;
            _lblStatus.Text = msg;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        string username = _txtUsername.Text.Trim();
        string password = _txtPassword.Text;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Please enter both username and password.";
            return;
        }

        SetBusy(true, "Connecting to database and verifying credentials...");

        try
        {
            DatabaseConnection.InitializeDatabase();

            string hash = DatabaseConnection.HashPassword(password);
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT AdminID, Username, FullName
                FROM dbo.ADMIN
                WHERE Username = @Username AND PasswordHash = @PasswordHash;
                """,
                DatabaseConnection.Param("@Username", username),
                DatabaseConnection.Param("@PasswordHash", hash));

            if (dt.Rows.Count == 0)
            {
                _lblStatus.ForeColor = UiTheme.Danger;
                _lblStatus.Text = "Invalid username or password. Please try again.";
                _txtPassword.SelectAll();
                _txtPassword.Focus();
                return;
            }

            DataRow row = dt.Rows[0];
            AppSession.AdminID = Convert.ToInt32(row["AdminID"]);
            AppSession.Username = Convert.ToString(row["Username"]) ?? username;
            AppSession.FullName = Convert.ToString(row["FullName"]) ?? "Administrator";

            _lblStatus.Text = string.Empty;
            var dashboard = new DashboardForm();
            dashboard.LogoutRequested += (_, _) =>
            {
                AppSession.Clear();
                _txtPassword.Clear();
                _lblStatus.Text = string.Empty;
                Show();
                _txtPassword.Focus();
            };
            dashboard.FormClosed += (_, _) =>
            {
                if (!Visible)
                    Close();
            };

            Hide();
            dashboard.Show();
        }
        catch (Exception ex)
        {
            _lblStatus.ForeColor = UiTheme.Danger;
            _lblStatus.Text = "Database error: " + ex.Message;
            UiTheme.ShowError($"Could not sign in.\n\n{ex.Message}", "Login Error");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy, string? statusText = null)
    {
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        _btnLogin.Enabled = !busy;
        _btnTestDb.Enabled = !busy;
        if (statusText != null)
        {
            _lblStatus.ForeColor = UiTheme.Primary;
            _lblStatus.Text = statusText;
            Application.DoEvents();
        }
    }
}

using System.Data;
using System.Drawing.Drawing2D;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class DashboardForm : Form
{
    public event EventHandler? LogoutRequested;

    private readonly Panel _sidebarPanel;
    private readonly Panel _contentPanel;
    private readonly Label _lblHeaderTitle;
    private readonly Label _lblHeaderDate;
    private readonly Label _lblAdminBadge;
    private readonly System.Windows.Forms.Timer _clockTimer;
    private readonly Dictionary<string, Button> _navButtons = new();
    private readonly Panel _activeIndicator;

    private Panel? _homeView;
    private Form? _activeChildForm;
    private bool _isLoggingOut;

    // Dashboard KPI labels
    private Label _kpiCustomers = null!;
    private Label _kpiCustomersSub = null!;
    private Label _kpiVehicles = null!;
    private Label _kpiVehiclesSub = null!;
    private Label _kpiActiveBookings = null!;
    private Label _kpiActiveBookingsSub = null!;
    private Label _kpiLowStock = null!;
    private Label _kpiLowStockSub = null!;
    private Label _kpiRevenue = null!;
    private Label _kpiRevenueSub = null!;

    // Dashboard charts & recent grid
    private Panel _revenueChartPanel = null!;
    private Panel _statusChartPanel = null!;
    private DataGridView _recentBookingsGrid = null!;
    private List<(string Label, decimal Revenue)> _monthlyRevenueData = [];
    private Dictionary<string, int> _statusBreakdownData = new();

    public DashboardForm()
    {
        Text = "AutoCare Pro — Vehicle Service Center Management System";
        Size = new Size(1340, 820);
        MinimumSize = new Size(1080, 680);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        // Sidebar
        _sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 232,
            BackColor = UiTheme.SidebarBg
        };

        var sidebarBrand = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = UiTheme.SidebarDarker
        };
        sidebarBrand.Paint += (_, e) =>
        {
            using var brush = new SolidBrush(UiTheme.Primary);
            e.Graphics.FillEllipse(brush, 18, 19, 36, 36);
            using var pen = new Pen(Color.White, 2.2f);
            e.Graphics.DrawEllipse(pen, 26, 27, 20, 20);
            using var core = new SolidBrush(Color.White);
            e.Graphics.FillEllipse(core, 33, 34, 6, 6);
        };

        var lblAppName = new Label
        {
            Text = "AutoCare Pro",
            Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(64, 16),
            AutoSize = true
        };
        var lblAppSub = new Label
        {
            Text = "SERVICE CENTER",
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(148, 163, 184),
            Location = new Point(66, 42),
            AutoSize = true
        };
        sidebarBrand.Controls.AddRange([lblAppName, lblAppSub]);

        _activeIndicator = new Panel
        {
            Width = 4,
            Height = 44,
            BackColor = UiTheme.Primary,
            Visible = false
        };

        var navContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 10, 0, 10),
            AutoScroll = true
        };
        navContainer.Controls.Add(_activeIndicator);

        (string Key, string Text)[] navItems =
        [
            ("Dashboard", "  ⊞   Dashboard"),
            ("Customers", "  ◉   Customers"),
            ("Vehicles",  "  ◈   Vehicles"),
            ("Services",  "  ✦   Service Catalog"),
            ("Mechanics", "  ⚒   Mechanics"),
            ("Bookings",  "  ▤   Job Bookings"),
            ("SpareParts","  ▦   Spare Parts"),
            ("Billing",   "  ₹   Billing & Invoices"),
            ("Reports",   "  ▥   Reports")
        ];

        int y = 10;
        foreach (var (key, text) in navItems)
        {
            var btn = CreateNavButton(key, text, y);
            _navButtons[key] = btn;
            navContainer.Controls.Add(btn);
            y += 46;
        }

        // Bottom Logout area
        var logoutContainer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 70,
            BackColor = UiTheme.SidebarDarker,
            Padding = new Padding(14, 14, 14, 14)
        };
        var btnLogout = UiTheme.CreateButton("⏻   Logout", Color.FromArgb(51, 65, 85), Color.White, width: 204, height: 38);
        btnLogout.Dock = DockStyle.Fill;
        btnLogout.Click += (_, _) =>
        {
            if (UiTheme.Confirm("Are you sure you want to log out?", "Logout"))
            {
                _isLoggingOut = true;
                LogoutRequested?.Invoke(this, EventArgs.Empty);
                Close();
            }
        };
        logoutContainer.Controls.Add(btnLogout);

        _sidebarPanel.Controls.Add(navContainer);
        _sidebarPanel.Controls.Add(sidebarBrand);
        _sidebarPanel.Controls.Add(logoutContainer);

        // Top header bar
        var headerBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = UiTheme.CardBg
        };
        headerBar.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.BorderColor, 1);
            e.Graphics.DrawLine(pen, 0, headerBar.Height - 1, headerBar.Width, headerBar.Height - 1);
        };

        _lblHeaderTitle = new Label
        {
            Text = "Dashboard Overview",
            Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(24, 17),
            AutoSize = true
        };

        _lblHeaderDate = new Label
        {
            Text = DateTime.Now.ToString("ddd, dd MMM yyyy  |  hh:mm tt"),
            Font = UiTheme.LabelFont,
            ForeColor = UiTheme.TextMuted,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Location = new Point(headerBar.Width - 430, 22)
        };

        _lblAdminBadge = new Label
        {
            Text = $"👤 {AppSession.FullName}",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.Primary,
            BackColor = UiTheme.InfoBg,
            Padding = new Padding(10, 5, 10, 5),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Location = new Point(headerBar.Width - 200, 17)
        };

        headerBar.Resize += (_, _) =>
        {
            _lblAdminBadge.Left = headerBar.ClientSize.Width - _lblAdminBadge.Width - 24;
            _lblHeaderDate.Left = _lblAdminBadge.Left - _lblHeaderDate.Width - 24;
        };

        headerBar.Controls.AddRange([_lblHeaderTitle, _lblHeaderDate, _lblAdminBadge]);

        // Main content container
        _contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CanvasBg
        };

        Controls.Add(_contentPanel);
        Controls.Add(headerBar);
        Controls.Add(_sidebarPanel);

        _clockTimer = new System.Windows.Forms.Timer { Interval = 15000 };
        _clockTimer.Tick += (_, _) => _lblHeaderDate.Text = DateTime.Now.ToString("ddd, dd MMM yyyy  |  hh:mm tt");
        _clockTimer.Start();

        FormClosed += (_, _) =>
        {
            _clockTimer.Stop();
            _clockTimer.Dispose();
            if (!_isLoggingOut)
                _activeChildForm?.Dispose();
        };

        BuildHomeView();
        NavigateTo("Dashboard");
    }

    private Button CreateNavButton(string key, string text, int top)
    {
        var btn = new Button
        {
            Text = text,
            Tag = key,
            Location = new Point(0, top),
            Size = new Size(232, 44),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(14, 0, 0, 0),
            Font = new Font("Segoe UI", 9.75f, FontStyle.Regular),
            ForeColor = UiTheme.SidebarText,
            BackColor = UiTheme.SidebarBg,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;
        btn.Click += (_, _) => NavigateTo(key);
        return btn;
    }

    public void NavigateTo(string key, int? selectedBookingId = null)
    {
        foreach (var kv in _navButtons)
        {
            bool active = kv.Key == key;
            kv.Value.BackColor = active ? Color.FromArgb(40, 54, 76) : UiTheme.SidebarBg;
            kv.Value.ForeColor = active ? Color.White : UiTheme.SidebarText;
            kv.Value.Font = new Font("Segoe UI", 9.75f, active ? FontStyle.Bold : FontStyle.Regular);
            if (active)
            {
                _activeIndicator.Top = kv.Value.Top;
                _activeIndicator.Visible = true;
                _activeIndicator.BringToFront();
            }
        }

        if (_activeChildForm != null)
        {
            _contentPanel.Controls.Remove(_activeChildForm);
            _activeChildForm.Dispose();
            _activeChildForm = null;
        }

        if (key == "Dashboard")
        {
            _lblHeaderTitle.Text = "Dashboard Overview";
            if (_homeView != null)
            {
                if (!_contentPanel.Controls.Contains(_homeView))
                    _contentPanel.Controls.Add(_homeView);
                _homeView.Visible = true;
                _homeView.BringToFront();
            }
            LoadDashboardMetrics();
            return;
        }

        if (_homeView != null)
            _homeView.Visible = false;

        Form child = key switch
        {
            "Customers" => new CustomerForm(),
            "Vehicles" => new VehicleForm(),
            "Services" => new ServiceForm(),
            "Mechanics" => new MechanicForm(),
            "Bookings" => new BookingForm(bookingId => NavigateTo("Billing", bookingId)),
            "SpareParts" => new SparePartsForm(),
            "Billing" => new BillingForm(selectedBookingId),
            "Reports" => new ReportsForm(),
            _ => new CustomerForm()
        };

        _lblHeaderTitle.Text = key switch
        {
            "Customers" => "Customer Management",
            "Vehicles" => "Vehicle Management",
            "Services" => "Service Catalog",
            "Mechanics" => "Mechanic Management",
            "Bookings" => "Service Bookings & Job Cards",
            "SpareParts" => "Spare Parts Inventory",
            "Billing" => "Billing & Printable Invoices",
            "Reports" => "Service History & Revenue Reports",
            _ => key
        };

        _activeChildForm = child;
        child.TopLevel = false;
        child.FormBorderStyle = FormBorderStyle.None;
        child.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(child);
        child.Show();
        child.BringToFront();
    }

    private void BuildHomeView()
    {
        _homeView = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CanvasBg,
            AutoScroll = true,
            Padding = new Padding(18)
        };

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = UiTheme.CanvasBg
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        // Row 1: KPI Cards
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 122,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 12)
        };
        for (int i = 0; i < 5; i++)
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));

        kpiRow.Controls.Add(UiTheme.CreateKpiCard("Customers", "0", "Registered owners", UiTheme.Primary, out _kpiCustomers, out _kpiCustomersSub), 0, 0);
        kpiRow.Controls.Add(UiTheme.CreateKpiCard("Vehicles", "0", "In registry", Color.FromArgb(14, 165, 233), out _kpiVehicles, out _kpiVehiclesSub), 1, 0);
        kpiRow.Controls.Add(UiTheme.CreateKpiCard("Active Jobs", "0", "Pending / In progress", UiTheme.Warning, out _kpiActiveBookings, out _kpiActiveBookingsSub), 2, 0);
        kpiRow.Controls.Add(UiTheme.CreateKpiCard("Low Stock", "0", "Need reorder", UiTheme.Danger, out _kpiLowStock, out _kpiLowStockSub), 3, 0);
        kpiRow.Controls.Add(UiTheme.CreateKpiCard("Total Revenue", "₹0.00", "Paid invoices", UiTheme.Success, out _kpiRevenue, out _kpiRevenueSub), 4, 0);
        foreach (Control c in kpiRow.Controls) c.Dock = DockStyle.Fill;

        // Row 2: Charts row
        var chartRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 290,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 14)
        };
        chartRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));
        chartRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));

        var revCard = UiTheme.CreateCard(new Padding(16));
        revCard.Dock = DockStyle.Fill;
        revCard.Margin = new Padding(6);
        var revTitle = new Label
        {
            Text = "Revenue Overview (Recent Months)",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 26
        };
        _revenueChartPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        _revenueChartPanel.Paint += RevenueChartPanel_Paint;
        revCard.Controls.Add(_revenueChartPanel);
        revCard.Controls.Add(revTitle);

        var statusCard = UiTheme.CreateCard(new Padding(16));
        statusCard.Dock = DockStyle.Fill;
        statusCard.Margin = new Padding(6);
        var statusTitle = new Label
        {
            Text = "Bookings by Status",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 26
        };
        _statusChartPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        _statusChartPanel.Paint += StatusChartPanel_Paint;
        statusCard.Controls.Add(_statusChartPanel);
        statusCard.Controls.Add(statusTitle);

        chartRow.Controls.Add(revCard, 0, 0);
        chartRow.Controls.Add(statusCard, 1, 0);

        // Row 3: Recent Bookings Grid
        var recentCard = UiTheme.CreateCard(new Padding(16));
        recentCard.Dock = DockStyle.Top;
        recentCard.Height = 280;
        recentCard.Margin = new Padding(6);

        var recentHeader = new Panel { Dock = DockStyle.Top, Height = 36 };
        var recentTitle = new Label
        {
            Text = "Recent Service Bookings",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(0, 4),
            AutoSize = true
        };
        var btnNewBooking = UiTheme.CreateButton("+ New Booking", UiTheme.Primary, Color.White, width: 130, height: 30);
        btnNewBooking.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNewBooking.Location = new Point(recentHeader.Width - 270, 0);
        btnNewBooking.Click += (_, _) => NavigateTo("Bookings");

        var btnRefresh = UiTheme.CreateButton("↻ Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 100, height: 30);
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Location = new Point(recentHeader.Width - 130, 0);
        btnRefresh.Click += (_, _) => LoadDashboardMetrics();

        recentHeader.Resize += (_, _) =>
        {
            btnRefresh.Left = recentHeader.ClientSize.Width - btnRefresh.Width;
            btnNewBooking.Left = btnRefresh.Left - btnNewBooking.Width - 8;
        };
        recentHeader.Controls.AddRange([recentTitle, btnNewBooking, btnRefresh]);

        _recentBookingsGrid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_recentBookingsGrid);
        _recentBookingsGrid.CellFormatting += RecentBookingsGrid_CellFormatting;

        recentCard.Controls.Add(_recentBookingsGrid);
        recentCard.Controls.Add(recentHeader);

        // Row 4: Quick Navigation Strip
        var quickRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Margin = new Padding(6, 8, 6, 4),
            FlowDirection = FlowDirection.LeftToRight
        };
        var qCust = UiTheme.CreateButton("+ Add Customer", UiTheme.Secondary, width: 140);
        qCust.Click += (_, _) => NavigateTo("Customers");
        var qVeh = UiTheme.CreateButton("+ Add Vehicle", UiTheme.Secondary, width: 130);
        qVeh.Click += (_, _) => NavigateTo("Vehicles");
        var qParts = UiTheme.CreateButton("View Low Stock", UiTheme.Warning, Color.White, width: 140);
        qParts.Click += (_, _) => NavigateTo("SpareParts");
        var qBill = UiTheme.CreateButton("Create Invoice", UiTheme.Success, Color.White, width: 135);
        qBill.Click += (_, _) => NavigateTo("Billing");
        var qRep = UiTheme.CreateButton("Open Reports", UiTheme.Primary, Color.White, width: 130);
        qRep.Click += (_, _) => NavigateTo("Reports");
        quickRow.Controls.AddRange([qCust, qVeh, qParts, qBill, qRep]);

        rootLayout.Controls.Add(kpiRow, 0, 0);
        rootLayout.Controls.Add(chartRow, 0, 1);
        rootLayout.Controls.Add(recentCard, 0, 2);
        rootLayout.Controls.Add(quickRow, 0, 3);

        _homeView.Controls.Add(rootLayout);
        _contentPanel.Controls.Add(_homeView);
    }

    private void LoadDashboardMetrics()
    {
        try
        {
            int customers = Convert.ToInt32(DatabaseConnection.ExecuteScalar("SELECT COUNT(*) FROM dbo.CUSTOMER;") ?? 0);
            int vehicles = Convert.ToInt32(DatabaseConnection.ExecuteScalar("SELECT COUNT(*) FROM dbo.VEHICLE;") ?? 0);
            int activeJobs = Convert.ToInt32(DatabaseConnection.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.BOOKING WHERE Status IN (N'Pending', N'In Progress');") ?? 0);
            int completedJobs = Convert.ToInt32(DatabaseConnection.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.BOOKING WHERE Status = N'Completed';") ?? 0);
            int lowStock = Convert.ToInt32(DatabaseConnection.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.SPARE_PARTS WHERE StockQuantity <= ReorderLevel;") ?? 0);
            decimal totalRev = Convert.ToDecimal(DatabaseConnection.ExecuteScalar(
                "SELECT ISNULL(SUM(TotalAmount), 0) FROM dbo.BILL WHERE PaymentStatus = N'Paid';") ?? 0m);
            decimal pendingRev = Convert.ToDecimal(DatabaseConnection.ExecuteScalar(
                "SELECT ISNULL(SUM(TotalAmount), 0) FROM dbo.BILL WHERE PaymentStatus <> N'Paid';") ?? 0m);

            _kpiCustomers.Text = customers.ToString();
            _kpiCustomersSub.Text = "Registered owners";
            _kpiVehicles.Text = vehicles.ToString();
            _kpiVehiclesSub.Text = "Serviced fleet";
            _kpiActiveBookings.Text = activeJobs.ToString();
            _kpiActiveBookingsSub.Text = $"{completedJobs} completed total";
            _kpiLowStock.Text = lowStock.ToString();
            _kpiLowStockSub.Text = lowStock > 0 ? "Action required" : "Inventory healthy";
            _kpiRevenue.Text = UiTheme.FormatCurrency(totalRev);
            _kpiRevenueSub.Text = pendingRev > 0 ? $"Pending: {UiTheme.FormatCurrency(pendingRev)}" : "All invoices paid";

            // Monthly revenue for chart (last 6 months with actual bills)
            DataTable revTable = DatabaseConnection.ExecuteQuery(
                """
                SELECT TOP 6
                    FORMAT(BillDate, 'MMM yy') AS MonthLabel,
                    YEAR(BillDate) AS Yr,
                    MONTH(BillDate) AS Mo,
                    SUM(TotalAmount) AS Revenue
                FROM dbo.BILL
                GROUP BY FORMAT(BillDate, 'MMM yy'), YEAR(BillDate), MONTH(BillDate)
                ORDER BY Yr ASC, Mo ASC;
                """);

            _monthlyRevenueData = revTable.Rows.Cast<DataRow>()
                .Select(r => (Convert.ToString(r["MonthLabel"]) ?? "", Convert.ToDecimal(r["Revenue"])))
                .ToList();

            // Status breakdown
            DataTable statusTable = DatabaseConnection.ExecuteQuery(
                "SELECT Status, COUNT(*) AS Cnt FROM dbo.BOOKING GROUP BY Status;");
            _statusBreakdownData = new Dictionary<string, int>
            {
                ["Pending"] = 0,
                ["In Progress"] = 0,
                ["Completed"] = 0
            };
            foreach (DataRow r in statusTable.Rows)
            {
                string st = Convert.ToString(r["Status"]) ?? "Pending";
                _statusBreakdownData[st] = Convert.ToInt32(r["Cnt"]);
            }

            // Recent bookings grid
            DataTable recent = DatabaseConnection.ExecuteQuery(
                """
                SELECT TOP 8
                    b.BookingID,
                    'JC-' + RIGHT('0000' + CAST(b.BookingID AS VARCHAR(10)), 4) AS JobCard,
                    c.FullName AS Customer,
                    v.LicensePlate + ' (' + v.Make + ' ' + v.Model + ')' AS Vehicle,
                    s.ServiceName AS Service,
                    ISNULL(m.FullName, 'Unassigned') AS Mechanic,
                    b.BookingDate AS Date,
                    b.Status
                FROM dbo.BOOKING b
                INNER JOIN dbo.CUSTOMER c ON b.CustomerID = c.CustomerID
                INNER JOIN dbo.VEHICLE  v ON b.VehicleID  = v.VehicleID
                INNER JOIN dbo.SERVICE  s ON b.ServiceID  = s.ServiceID
                LEFT  JOIN dbo.MECHANIC m ON b.MechanicID = m.MechanicID
                ORDER BY b.BookingDate DESC, b.BookingID DESC;
                """);

            _recentBookingsGrid.DataSource = recent;
            if (_recentBookingsGrid.Columns.Contains("BookingID"))
                _recentBookingsGrid.Columns["BookingID"]!.Visible = false;
            if (_recentBookingsGrid.Columns.Contains("Date"))
                _recentBookingsGrid.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";

            _revenueChartPanel.Invalidate();
            _statusChartPanel.Invalidate();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to load dashboard metrics.\n\n{ex.Message}", "Dashboard Error");
        }
    }

    private void RecentBookingsGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _recentBookingsGrid.Columns[e.ColumnIndex].Name != "Status")
            return;

        string status = Convert.ToString(e.Value) ?? "";
        switch (status)
        {
            case "Completed":
                e.CellStyle!.BackColor = UiTheme.SuccessBg;
                e.CellStyle.ForeColor = UiTheme.SuccessText;
                break;
            case "In Progress":
                e.CellStyle!.BackColor = UiTheme.InfoBg;
                e.CellStyle.ForeColor = UiTheme.InfoText;
                break;
            case "Pending":
                e.CellStyle!.BackColor = UiTheme.WarningBg;
                e.CellStyle.ForeColor = UiTheme.WarningText;
                break;
        }
        e.CellStyle!.Font = UiTheme.LabelBoldFont;
    }

    private void RevenueChartPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = _revenueChartPanel.ClientRectangle;
        if (rect.Width < 100 || rect.Height < 80) return;

        if (_monthlyRevenueData.Count == 0)
        {
            TextRenderer.DrawText(g, "No billing data yet. Create invoices to see revenue trends.",
                UiTheme.LabelFont, rect, UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int padLeft = 64, padRight = 24, padTop = 26, padBottom = 36;
        var plot = new Rectangle(padLeft, padTop, rect.Width - padLeft - padRight, rect.Height - padTop - padBottom);
        decimal maxVal = Math.Max(1000m, _monthlyRevenueData.Max(x => x.Revenue) * 1.18m);

        using var gridPen = new Pen(Color.FromArgb(226, 232, 240), 1) { DashStyle = DashStyle.Dash };
        using var axisBrush = new SolidBrush(UiTheme.TextMuted);
        using var smallFont = new Font("Segoe UI", 8f);

        // Horizontal grid lines
        int steps = 4;
        for (int i = 0; i <= steps; i++)
        {
            int y = plot.Bottom - (int)(plot.Height * (i / (float)steps));
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            decimal val = maxVal * i / steps;
            string lbl = val >= 1000 ? $"₹{val / 1000:N1}k" : $"₹{val:N0}";
            var sz = g.MeasureString(lbl, smallFont);
            g.DrawString(lbl, smallFont, axisBrush, plot.Left - sz.Width - 6, y - sz.Height / 2);
        }

        int count = _monthlyRevenueData.Count;
        float slot = plot.Width / (float)Math.Max(count, 1);
        float barW = Math.Min(64f, slot * 0.56f);

        for (int i = 0; i < count; i++)
        {
            var (label, rev) = _monthlyRevenueData[i];
            float barH = (float)(rev / maxVal) * plot.Height;
            float x = plot.Left + i * slot + (slot - barW) / 2f;
            float y = plot.Bottom - barH;

            using var barBrush = new LinearGradientBrush(
                new RectangleF(x, Math.Min(y, plot.Bottom - 1), barW, Math.Max(barH, 2)),
                UiTheme.Primary,
                Color.FromArgb(96, 165, 250),
                LinearGradientMode.Vertical);
            g.FillRectangle(barBrush, x, y, barW, Math.Max(barH, 2));

            // Value label above bar
            string vTxt = $"₹{rev:N0}";
            var vsz = g.MeasureString(vTxt, smallFont);
            using var valBrush = new SolidBrush(UiTheme.TextPrimary);
            g.DrawString(vTxt, smallFont, valBrush, x + (barW - vsz.Width) / 2f, Math.Max(2, y - vsz.Height - 2));

            // Month label below bar
            var lsz = g.MeasureString(label, smallFont);
            g.DrawString(label, smallFont, axisBrush, x + (barW - lsz.Width) / 2f, plot.Bottom + 8);
        }
    }

    private void StatusChartPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = _statusChartPanel.ClientRectangle;
        if (rect.Width < 120 || rect.Height < 80) return;

        int total = _statusBreakdownData.Values.Sum();
        if (total == 0)
        {
            TextRenderer.DrawText(g, "No bookings recorded yet.",
                UiTheme.LabelFont, rect, UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        (string Name, Color Color)[] series =
        [
            ("Completed", UiTheme.Success),
            ("In Progress", UiTheme.Primary),
            ("Pending", UiTheme.Warning)
        ];

        int diameter = Math.Min(rect.Height - 36, Math.Min(164, rect.Width / 2 - 10));
        var pieRect = new Rectangle(16, (rect.Height - diameter) / 2, diameter, diameter);

        float startAngle = -90f;
        foreach (var (name, color) in series)
        {
            int count = _statusBreakdownData.GetValueOrDefault(name, 0);
            if (count <= 0) continue;
            float sweep = 360f * count / total;
            using var b = new SolidBrush(color);
            g.FillPie(b, pieRect, startAngle, sweep);
            startAngle += sweep;
        }

        // Inner donut cutout
        int inner = (int)(diameter * 0.56f);
        var innerRect = new Rectangle(pieRect.X + (diameter - inner) / 2, pieRect.Y + (diameter - inner) / 2, inner, inner);
        using (var whiteBrush = new SolidBrush(Color.White))
            g.FillEllipse(whiteBrush, innerRect);

        // Center total count
        using (var numFont = new Font("Segoe UI", 16f, FontStyle.Bold))
        using (var numBrush = new SolidBrush(UiTheme.TextPrimary))
        using (var subFont = new Font("Segoe UI", 7.5f, FontStyle.Regular))
        using (var subBrush = new SolidBrush(UiTheme.TextMuted))
        {
            string tStr = total.ToString();
            var tsz = g.MeasureString(tStr, numFont);
            g.DrawString(tStr, numFont, numBrush,
                innerRect.X + (innerRect.Width - tsz.Width) / 2,
                innerRect.Y + (innerRect.Height - tsz.Height) / 2 - 7);
            string sStr = "TOTAL";
            var ssz = g.MeasureString(sStr, subFont);
            g.DrawString(sStr, subFont, subBrush,
                innerRect.X + (innerRect.Width - ssz.Width) / 2,
                innerRect.Y + (innerRect.Height - ssz.Height) / 2 + 12);
        }

        // Legend
        int lx = pieRect.Right + 22;
        int ly = Math.Max(20, (rect.Height - (series.Length * 36)) / 2);
        using var legendFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var subLegendFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        foreach (var (name, color) in series)
        {
            int count = _statusBreakdownData.GetValueOrDefault(name, 0);
            double pct = total > 0 ? (count * 100.0 / total) : 0;
            using var swatch = new SolidBrush(color);
            g.FillRectangle(swatch, lx, ly + 4, 12, 12);
            using var textB = new SolidBrush(UiTheme.TextPrimary);
            g.DrawString(name, legendFont, textB, lx + 20, ly);
            using var mutedB = new SolidBrush(UiTheme.TextMuted);
            g.DrawString($"{count} jobs ({pct:0}%)", subLegendFont, mutedB, lx + 20, ly + 17);
            ly += 42;
        }
    }
}

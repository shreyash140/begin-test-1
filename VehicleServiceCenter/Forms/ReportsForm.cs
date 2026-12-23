using System.Data;
using System.Text;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class ReportsForm : Form
{
    private readonly TabControl _tabs;

    // Service History Tab
    private readonly DateTimePicker _dtpFrom;
    private readonly DateTimePicker _dtpTo;
    private readonly ComboBox _cmbCustomer;
    private readonly ComboBox _cmbVehicle;
    private readonly ComboBox _cmbStatus;
    private readonly DataGridView _historyGrid;
    private readonly Label _lblHistorySummary;

    // Revenue Tabs
    private readonly DataGridView _dailyGrid;
    private readonly Label _lblDailySummary;
    private readonly DataGridView _monthlyGrid;
    private readonly Label _lblMonthlySummary;

    private sealed class FilterItem(int id, string text)
    {
        public int Id { get; } = id;
        public string Text { get; } = text;
        public override string ToString() => Text;
    }

    public ReportsForm()
    {
        Text = "Reports & Service History";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Reports & Service History", "Analyze complete service records, filter by customer/vehicle/date, and review revenue summaries.");

        _tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
            Padding = new Point(16, 6)
        };

        // ==================== TAB 1: SERVICE HISTORY ====================
        var tabHistory = new TabPage("Service History") { BackColor = UiTheme.CanvasBg, Padding = new Padding(14) };
        var histCard = UiTheme.CreateCard(new Padding(16));
        histCard.Dock = DockStyle.Fill;

        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 68,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 4, 0, 4)
        };

        _dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Value = DateTime.Today.AddMonths(-6), Font = UiTheme.LabelFont };
        _dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Value = DateTime.Today, Font = UiTheme.LabelFont };
        _cmbCustomer = UiTheme.CreateComboBox();
        _cmbCustomer.Width = 175;
        _cmbVehicle = UiTheme.CreateComboBox();
        _cmbVehicle.Width = 175;
        _cmbStatus = UiTheme.CreateComboBox();
        _cmbStatus.Width = 118;
        _cmbStatus.Items.AddRange(["All", "Pending", "In Progress", "Completed"]);
        _cmbStatus.SelectedIndex = 0;

        var btnApply = UiTheme.CreateButton("Apply Filter", UiTheme.Primary, width: 108, height: 30);
        btnApply.Click += (_, _) => LoadServiceHistory();
        var btnReset = UiTheme.CreateButton("Reset", UiTheme.Secondary, width: 72, height: 30);
        btnReset.Click += (_, _) =>
        {
            _dtpFrom.Value = DateTime.Today.AddMonths(-6);
            _dtpTo.Value = DateTime.Today;
            if (_cmbCustomer.Items.Count > 0) _cmbCustomer.SelectedIndex = 0;
            if (_cmbVehicle.Items.Count > 0) _cmbVehicle.SelectedIndex = 0;
            _cmbStatus.SelectedIndex = 0;
            LoadServiceHistory();
        };
        _historyGrid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_historyGrid);

        var btnExportHist = UiTheme.CreateButton("Export CSV", UiTheme.Success, width: 102, height: 30);
        btnExportHist.Click += (_, _) => ExportGridToCsv(_historyGrid, "service_history.csv");

        filterBar.Controls.AddRange([
            MakeInlineLabel("From:"), _dtpFrom,
            MakeInlineLabel("To:"), _dtpTo,
            MakeInlineLabel("Customer:"), _cmbCustomer,
            MakeInlineLabel("Vehicle:"), _cmbVehicle,
            MakeInlineLabel("Status:"), _cmbStatus,
            btnApply, btnReset, btnExportHist
        ]);

        _lblHistorySummary = CreateSummaryFooter();
        histCard.Controls.Add(_historyGrid);
        histCard.Controls.Add(_lblHistorySummary);
        histCard.Controls.Add(filterBar);
        tabHistory.Controls.Add(histCard);

        // ==================== TAB 2: DAILY REVENUE ====================
        var tabDaily = new TabPage("Daily Revenue") { BackColor = UiTheme.CanvasBg, Padding = new Padding(14) };
        var dailyCard = UiTheme.CreateCard(new Padding(16));
        dailyCard.Dock = DockStyle.Fill;

        _dailyGrid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_dailyGrid);

        var dailyToolbar = new Panel { Dock = DockStyle.Top, Height = 42 };
        var dailyTitle = new Label { Text = "Daily Revenue Breakdown", Font = UiTheme.SectionTitleFont, ForeColor = UiTheme.TextPrimary, Location = new Point(0, 8), AutoSize = true };
        var btnDailyExport = UiTheme.CreateButton("Export CSV", UiTheme.Success, width: 106, height: 30);
        btnDailyExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDailyExport.Location = new Point(dailyToolbar.Width - 110, 4);
        btnDailyExport.Click += (_, _) => ExportGridToCsv(_dailyGrid, "daily_revenue.csv");
        var btnDailyRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 88, height: 30);
        btnDailyRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDailyRefresh.Location = new Point(dailyToolbar.Width - 206, 4);
        btnDailyRefresh.Click += (_, _) => LoadDailyRevenue();
        dailyToolbar.Resize += (_, _) =>
        {
            btnDailyExport.Left = dailyToolbar.ClientSize.Width - btnDailyExport.Width;
            btnDailyRefresh.Left = btnDailyExport.Left - btnDailyRefresh.Width - 8;
        };
        dailyToolbar.Controls.AddRange([dailyTitle, btnDailyRefresh, btnDailyExport]);

        _lblDailySummary = CreateSummaryFooter();
        dailyCard.Controls.Add(_dailyGrid);
        dailyCard.Controls.Add(_lblDailySummary);
        dailyCard.Controls.Add(dailyToolbar);
        tabDaily.Controls.Add(dailyCard);

        // ==================== TAB 3: MONTHLY REVENUE ====================
        var tabMonthly = new TabPage("Monthly Revenue") { BackColor = UiTheme.CanvasBg, Padding = new Padding(14) };
        var monthlyCard = UiTheme.CreateCard(new Padding(16));
        monthlyCard.Dock = DockStyle.Fill;

        _monthlyGrid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_monthlyGrid);

        var monthlyToolbar = new Panel { Dock = DockStyle.Top, Height = 42 };
        var monthlyTitle = new Label { Text = "Monthly Revenue Summary", Font = UiTheme.SectionTitleFont, ForeColor = UiTheme.TextPrimary, Location = new Point(0, 8), AutoSize = true };
        var btnMonthlyExport = UiTheme.CreateButton("Export CSV", UiTheme.Success, width: 106, height: 30);
        btnMonthlyExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMonthlyExport.Location = new Point(monthlyToolbar.Width - 110, 4);
        btnMonthlyExport.Click += (_, _) => ExportGridToCsv(_monthlyGrid, "monthly_revenue.csv");
        var btnMonthlyRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 88, height: 30);
        btnMonthlyRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMonthlyRefresh.Location = new Point(monthlyToolbar.Width - 206, 4);
        btnMonthlyRefresh.Click += (_, _) => LoadMonthlyRevenue();
        monthlyToolbar.Resize += (_, _) =>
        {
            btnMonthlyExport.Left = monthlyToolbar.ClientSize.Width - btnMonthlyExport.Width;
            btnMonthlyRefresh.Left = btnMonthlyExport.Left - btnMonthlyRefresh.Width - 8;
        };
        monthlyToolbar.Controls.AddRange([monthlyTitle, btnMonthlyRefresh, btnMonthlyExport]);

        _lblMonthlySummary = CreateSummaryFooter();
        monthlyCard.Controls.Add(_monthlyGrid);
        monthlyCard.Controls.Add(_lblMonthlySummary);
        monthlyCard.Controls.Add(monthlyToolbar);
        tabMonthly.Controls.Add(monthlyCard);

        _tabs.TabPages.AddRange([tabHistory, tabDaily, tabMonthly]);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
        body.Controls.Add(_tabs);

        Controls.Add(body);
        Controls.Add(header);

        Load += (_, _) =>
        {
            LoadFilters();
            LoadServiceHistory();
            LoadDailyRevenue();
            LoadMonthlyRevenue();
        };
    }

    private static Label MakeInlineLabel(string text) => new()
    {
        Text = text,
        Font = UiTheme.LabelBoldFont,
        ForeColor = UiTheme.TextPrimary,
        AutoSize = true,
        Margin = new Padding(8, 6, 4, 0)
    };

    private static Label CreateSummaryFooter() => new()
    {
        Dock = DockStyle.Bottom,
        Height = 36,
        BackColor = UiTheme.CanvasBg,
        ForeColor = UiTheme.TextPrimary,
        Font = UiTheme.LabelBoldFont,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(12, 0, 12, 0),
        Text = "Summary: —"
    };

    private void LoadFilters()
    {
        try
        {
            _cmbCustomer.Items.Clear();
            _cmbCustomer.Items.Add(new FilterItem(0, "All Customers"));
            DataTable custDt = DatabaseConnection.ExecuteQuery("SELECT CustomerID, FullName FROM dbo.CUSTOMER ORDER BY FullName ASC;");
            foreach (DataRow r in custDt.Rows)
                _cmbCustomer.Items.Add(new FilterItem(Convert.ToInt32(r["CustomerID"]), Convert.ToString(r["FullName"]) ?? ""));
            _cmbCustomer.SelectedIndex = 0;

            _cmbVehicle.Items.Clear();
            _cmbVehicle.Items.Add(new FilterItem(0, "All Vehicles"));
            DataTable vehDt = DatabaseConnection.ExecuteQuery("SELECT VehicleID, LicensePlate, Make, Model FROM dbo.VEHICLE ORDER BY LicensePlate ASC;");
            foreach (DataRow r in vehDt.Rows)
                _cmbVehicle.Items.Add(new FilterItem(Convert.ToInt32(r["VehicleID"]), $"{r["LicensePlate"]} ({r["Make"]} {r["Model"]})"));
            _cmbVehicle.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load report filters.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadServiceHistory()
    {
        try
        {
            int customerId = (_cmbCustomer.SelectedItem as FilterItem)?.Id ?? 0;
            int vehicleId = (_cmbVehicle.SelectedItem as FilterItem)?.Id ?? 0;
            string status = _cmbStatus.SelectedItem?.ToString() ?? "All";

            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT
                    'JC-' + RIGHT('0000' + CAST(b.BookingID AS VARCHAR(10)), 4) AS JobCard,
                    b.BookingDate AS ServiceDate,
                    c.FullName AS Customer,
                    v.LicensePlate AS Plate,
                    v.Make + ' ' + v.Model AS Vehicle,
                    s.ServiceName AS Service,
                    ISNULL(m.FullName, N'Unassigned') AS Mechanic,
                    b.Status,
                    ISNULL(bl.TotalAmount, 0) AS BilledAmount,
                    ISNULL(bl.PaymentStatus, N'Unbilled') AS PaymentStatus
                FROM dbo.BOOKING b
                INNER JOIN dbo.CUSTOMER c ON b.CustomerID = c.CustomerID
                INNER JOIN dbo.VEHICLE  v ON b.VehicleID  = v.VehicleID
                INNER JOIN dbo.SERVICE  s ON b.ServiceID  = s.ServiceID
                LEFT  JOIN dbo.MECHANIC m ON b.MechanicID = m.MechanicID
                LEFT  JOIN dbo.BILL    bl ON b.BookingID  = bl.BookingID
                WHERE CAST(b.BookingDate AS DATE) BETWEEN @FromDate AND @ToDate
                  AND (@CustomerID = 0 OR b.CustomerID = @CustomerID)
                  AND (@VehicleID = 0 OR b.VehicleID = @VehicleID)
                  AND (@Status = N'All' OR b.Status = @Status)
                ORDER BY b.BookingDate DESC, b.BookingID DESC;
                """,
                DatabaseConnection.Param("@FromDate", _dtpFrom.Value.Date),
                DatabaseConnection.Param("@ToDate", _dtpTo.Value.Date),
                DatabaseConnection.Param("@CustomerID", customerId),
                DatabaseConnection.Param("@VehicleID", vehicleId),
                DatabaseConnection.Param("@Status", status));

            _historyGrid.DataSource = dt;
            if (_historyGrid.Columns.Contains("ServiceDate"))
                _historyGrid.Columns["ServiceDate"]!.DefaultCellStyle.Format = "dd MMM yyyy";
            if (_historyGrid.Columns.Contains("BilledAmount"))
            {
                _historyGrid.Columns["BilledAmount"]!.HeaderText = "Billed (₹)";
                _historyGrid.Columns["BilledAmount"]!.DefaultCellStyle.Format = "N2";
                _historyGrid.Columns["BilledAmount"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            decimal totalBilled = dt.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["BilledAmount"]));
            _lblHistorySummary.Text = $"Records: {dt.Rows.Count}   |   Total Billed Amount: {UiTheme.FormatCurrency(totalBilled)}";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load service history.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadDailyRevenue()
    {
        try
        {
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT
                    CAST(BillDate AS DATE) AS Date,
                    COUNT(*) AS Invoices,
                    SUM(ServiceCharge) AS ServiceRevenue,
                    SUM(PartsCharge) AS PartsRevenue,
                    SUM(TaxAmount) AS TaxCollected,
                    SUM(TotalAmount) AS TotalRevenue,
                    SUM(CASE WHEN PaymentStatus = N'Paid' THEN TotalAmount ELSE 0 END) AS PaidAmount,
                    SUM(CASE WHEN PaymentStatus <> N'Paid' THEN TotalAmount ELSE 0 END) AS PendingAmount
                FROM dbo.BILL
                GROUP BY CAST(BillDate AS DATE)
                ORDER BY Date DESC;
                """);

            _dailyGrid.DataSource = dt;
            if (_dailyGrid.Columns.Contains("Date"))
                _dailyGrid.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";
            FormatMoneyColumns(_dailyGrid, "ServiceRevenue", "PartsRevenue", "TaxCollected", "TotalRevenue", "PaidAmount", "PendingAmount");

            decimal totalRev = dt.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["TotalRevenue"]));
            int invoices = dt.Rows.Cast<DataRow>().Sum(r => Convert.ToInt32(r["Invoices"]));
            _lblDailySummary.Text = $"Days Recorded: {dt.Rows.Count}   |   Total Invoices: {invoices}   |   Cumulative Revenue: {UiTheme.FormatCurrency(totalRev)}";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load daily revenue summary.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadMonthlyRevenue()
    {
        try
        {
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT
                    FORMAT(BillDate, 'MMMM yyyy') AS Month,
                    YEAR(BillDate) AS Yr,
                    MONTH(BillDate) AS Mo,
                    COUNT(*) AS Invoices,
                    SUM(ServiceCharge) AS ServiceRevenue,
                    SUM(PartsCharge) AS PartsRevenue,
                    SUM(TaxAmount) AS TaxCollected,
                    SUM(TotalAmount) AS TotalRevenue,
                    SUM(CASE WHEN PaymentStatus = N'Paid' THEN TotalAmount ELSE 0 END) AS PaidAmount,
                    SUM(CASE WHEN PaymentStatus <> N'Paid' THEN TotalAmount ELSE 0 END) AS PendingAmount
                FROM dbo.BILL
                GROUP BY FORMAT(BillDate, 'MMMM yyyy'), YEAR(BillDate), MONTH(BillDate)
                ORDER BY Yr DESC, Mo DESC;
                """);

            _monthlyGrid.DataSource = dt;
            foreach (string hidden in new[] { "Yr", "Mo" })
            {
                if (_monthlyGrid.Columns.Contains(hidden))
                    _monthlyGrid.Columns[hidden]!.Visible = false;
            }
            FormatMoneyColumns(_monthlyGrid, "ServiceRevenue", "PartsRevenue", "TaxCollected", "TotalRevenue", "PaidAmount", "PendingAmount");

            decimal totalRev = dt.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["TotalRevenue"]));
            int invoices = dt.Rows.Cast<DataRow>().Sum(r => Convert.ToInt32(r["Invoices"]));
            _lblMonthlySummary.Text = $"Months Recorded: {dt.Rows.Count}   |   Total Invoices: {invoices}   |   Cumulative Revenue: {UiTheme.FormatCurrency(totalRev)}";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load monthly revenue summary.\n\n{ex.Message}", "Database Error");
        }
    }

    private static void FormatMoneyColumns(DataGridView grid, params string[] cols)
    {
        foreach (string col in cols)
        {
            if (grid.Columns.Contains(col))
            {
                grid.Columns[col]!.DefaultCellStyle.Format = "N2";
                grid.Columns[col]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }
    }

    private static void ExportGridToCsv(DataGridView grid, string defaultFileName)
    {
        if (grid.Rows.Count == 0)
        {
            UiTheme.ShowWarning("There are no rows to export.");
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = defaultFileName
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        try
        {
            var sb = new StringBuilder();
            var visibleCols = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
            sb.AppendLine(string.Join(",", visibleCols.Select(c => EscapeCsv(c.HeaderText))));

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                sb.AppendLine(string.Join(",", visibleCols.Select(c => EscapeCsv(Convert.ToString(row.Cells[c.Index].Value) ?? ""))));
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            UiTheme.ShowInfo($"Report exported successfully to:\n{sfd.FileName}", "Export Complete");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to export CSV.\n\n{ex.Message}", "Export Error");
        }
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}

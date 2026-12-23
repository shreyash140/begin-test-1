using System.Data;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;
using VehicleServiceCenter.Models;

namespace VehicleServiceCenter.Forms;

public class BookingForm : Form
{
    private readonly Action<int>? _onProceedToBilling;

    private readonly ComboBox _cmbCustomer;
    private readonly ComboBox _cmbVehicle;
    private readonly ComboBox _cmbService;
    private readonly ComboBox _cmbMechanic;
    private readonly DateTimePicker _dtpBookingDate;
    private readonly ComboBox _cmbStatus;
    private readonly TextBox _txtNotes;
    private readonly Label _lblServicePrice;

    private readonly ComboBox _cmbFilterStatus;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private readonly Label _lblCount;
    private readonly Button _btnBill;

    private int? _selectedBookingId;
    private bool _suppressCustomerCascade;

    private sealed class ComboItem(int id, string text, decimal price = 0m)
    {
        public int Id { get; } = id;
        public string Text { get; } = text;
        public decimal Price { get; } = price;
        public override string ToString() => Text;
    }

    public BookingForm(Action<int>? onProceedToBilling = null)
    {
        _onProceedToBilling = onProceedToBilling;

        Text = "Service Bookings & Job Cards";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Service Bookings & Job Cards", "Schedule service requests, assign mechanics, and track job card progress.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var formCard = UiTheme.CreateCard(new Padding(18));
        formCard.Dock = DockStyle.Left;
        formCard.Width = 350;
        formCard.AutoScroll = true;

        var formTitle = new Label
        {
            Text = "Job Card Details",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, 14),
            AutoSize = true
        };

        int y = 46;
        var lblCust = UiTheme.CreateFieldLabel("Customer *");
        lblCust.Location = new Point(18, y);
        _cmbCustomer = UiTheme.CreateComboBox();
        _cmbCustomer.Location = new Point(18, y + 20);
        _cmbCustomer.Width = 310;
        _cmbCustomer.SelectedIndexChanged += (_, _) =>
        {
            if (!_suppressCustomerCascade && _cmbCustomer.SelectedItem is ComboItem ci)
                LoadVehiclesForCustomer(ci.Id);
        };

        y += 54;
        var lblVeh = UiTheme.CreateFieldLabel("Vehicle *");
        lblVeh.Location = new Point(18, y);
        _cmbVehicle = UiTheme.CreateComboBox();
        _cmbVehicle.Location = new Point(18, y + 20);
        _cmbVehicle.Width = 310;

        y += 54;
        var lblSvc = UiTheme.CreateFieldLabel("Service Type *");
        lblSvc.Location = new Point(18, y);
        _cmbService = UiTheme.CreateComboBox();
        _cmbService.Location = new Point(18, y + 20);
        _cmbService.Width = 310;
        _lblServicePrice = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            ForeColor = UiTheme.Primary,
            Location = new Point(18, y + 46),
            AutoSize = true
        };
        _cmbService.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbService.SelectedItem is ComboItem ci)
                _lblServicePrice.Text = $"Estimated base charge: {UiTheme.FormatCurrency(ci.Price)}";
            else
                _lblServicePrice.Text = string.Empty;
        };

        y += 70;
        var lblMech = UiTheme.CreateFieldLabel("Assigned Mechanic");
        lblMech.Location = new Point(18, y);
        _cmbMechanic = UiTheme.CreateComboBox();
        _cmbMechanic.Location = new Point(18, y + 20);
        _cmbMechanic.Width = 310;

        y += 54;
        var lblDate = UiTheme.CreateFieldLabel("Booking Date *");
        lblDate.Location = new Point(18, y);
        _dtpBookingDate = new DateTimePicker
        {
            Font = UiTheme.LabelFont,
            Format = DateTimePickerFormat.Short,
            Location = new Point(18, y + 20),
            Width = 148
        };

        var lblStatus = UiTheme.CreateFieldLabel("Status *");
        lblStatus.Location = new Point(180, y);
        _cmbStatus = UiTheme.CreateComboBox();
        _cmbStatus.Location = new Point(180, y + 20);
        _cmbStatus.Width = 148;
        _cmbStatus.Items.AddRange(Booking.ValidStatuses);
        _cmbStatus.SelectedIndex = 0;

        y += 54;
        var lblNotes = UiTheme.CreateFieldLabel("Complaint / Job Notes");
        lblNotes.Location = new Point(18, y);
        _txtNotes = UiTheme.CreateTextBox(multiline: true, height: 68);
        _txtNotes.Location = new Point(18, y + 20);
        _txtNotes.Width = 310;
        _txtNotes.ScrollBars = ScrollBars.Vertical;

        y += 100;
        var btnAdd = UiTheme.CreateButton("Create Job", UiTheme.Primary, width: 150, height: 35);
        btnAdd.Location = new Point(18, y);
        btnAdd.Click += BtnAdd_Click;

        var btnUpdate = UiTheme.CreateButton("Update", UiTheme.Success, width: 150, height: 35);
        btnUpdate.Location = new Point(178, y);
        btnUpdate.Click += BtnUpdate_Click;

        y += 44;
        var btnDelete = UiTheme.CreateButton("Delete", UiTheme.Danger, width: 150, height: 35);
        btnDelete.Location = new Point(18, y);
        btnDelete.Click += BtnDelete_Click;

        var btnClear = UiTheme.CreateButton("Clear", UiTheme.Secondary, width: 150, height: 35);
        btnClear.Location = new Point(178, y);
        btnClear.Click += (_, _) => ClearFields();

        y += 46;
        _btnBill = UiTheme.CreateButton("Proceed to Billing  →", UiTheme.SuccessDark, width: 310, height: 36);
        _btnBill.Location = new Point(18, y);
        _btnBill.Enabled = false;
        _btnBill.Click += BtnBill_Click;

        formCard.Controls.AddRange([
            formTitle, lblCust, _cmbCustomer, lblVeh, _cmbVehicle,
            lblSvc, _cmbService, _lblServicePrice, lblMech, _cmbMechanic,
            lblDate, _dtpBookingDate, lblStatus, _cmbStatus,
            lblNotes, _txtNotes, btnAdd, btnUpdate, btnDelete, btnClear, _btnBill
        ]);

        var spacer = new Panel { Dock = DockStyle.Left, Width = 16 };

        var gridCard = UiTheme.CreateCard(new Padding(16));
        gridCard.Dock = DockStyle.Fill;

        var toolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
        var lblSearch = new Label
        {
            Text = "Search:",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(0, 9),
            AutoSize = true
        };
        _txtSearch = UiTheme.CreateTextBox();
        _txtSearch.Location = new Point(58, 6);
        _txtSearch.Width = 220;
        _txtSearch.PlaceholderText = "Customer, plate, service...";
        _txtSearch.TextChanged += (_, _) => LoadBookings();

        var lblFilter = new Label
        {
            Text = "Status:",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(290, 9),
            AutoSize = true
        };
        _cmbFilterStatus = UiTheme.CreateComboBox();
        _cmbFilterStatus.Location = new Point(342, 6);
        _cmbFilterStatus.Width = 128;
        _cmbFilterStatus.Items.AddRange(["All", "Pending", "In Progress", "Completed"]);
        _cmbFilterStatus.SelectedIndex = 0;
        _cmbFilterStatus.SelectedIndexChanged += (_, _) => LoadBookings();

        var btnRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 84, height: 30);
        btnRefresh.Location = new Point(480, 5);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            _cmbFilterStatus.SelectedIndex = 0;
            LoadDropdowns();
            LoadBookings();
        };

        _lblCount = new Label
        {
            Text = "0 bookings",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextMuted,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Location = new Point(toolbar.Width - 100, 10)
        };
        toolbar.Resize += (_, _) => _lblCount.Left = toolbar.ClientSize.Width - _lblCount.Width;
        toolbar.Controls.AddRange([lblSearch, _txtSearch, lblFilter, _cmbFilterStatus, btnRefresh, _lblCount]);

        _grid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_grid);
        _grid.SelectionChanged += Grid_SelectionChanged;
        _grid.CellFormatting += Grid_CellFormatting;

        gridCard.Controls.Add(_grid);
        gridCard.Controls.Add(toolbar);

        body.Controls.Add(gridCard);
        body.Controls.Add(spacer);
        body.Controls.Add(formCard);

        Controls.Add(body);
        Controls.Add(header);

        Load += (_, _) =>
        {
            LoadDropdowns();
            LoadBookings();
        };
    }

    private void LoadDropdowns()
    {
        try
        {
            _suppressCustomerCascade = true;
            _cmbCustomer.Items.Clear();
            DataTable custDt = DatabaseConnection.ExecuteQuery(
                "SELECT CustomerID, FullName, Phone FROM dbo.CUSTOMER ORDER BY FullName ASC;");
            foreach (DataRow r in custDt.Rows)
            {
                _cmbCustomer.Items.Add(new ComboItem(
                    Convert.ToInt32(r["CustomerID"]),
                    $"{r["FullName"]} ({r["Phone"]})"));
            }
            _suppressCustomerCascade = false;

            if (_cmbCustomer.Items.Count > 0)
                _cmbCustomer.SelectedIndex = 0;
            else
                _cmbVehicle.Items.Clear();

            _cmbService.Items.Clear();
            DataTable svcDt = DatabaseConnection.ExecuteQuery(
                "SELECT ServiceID, ServiceName, BasePrice FROM dbo.SERVICE ORDER BY ServiceName ASC;");
            foreach (DataRow r in svcDt.Rows)
            {
                decimal price = Convert.ToDecimal(r["BasePrice"]);
                _cmbService.Items.Add(new ComboItem(
                    Convert.ToInt32(r["ServiceID"]),
                    $"{r["ServiceName"]} — {UiTheme.FormatCurrency(price)}",
                    price));
            }
            if (_cmbService.Items.Count > 0) _cmbService.SelectedIndex = 0;

            _cmbMechanic.Items.Clear();
            _cmbMechanic.Items.Add(new ComboItem(0, "-- Unassigned --"));
            DataTable mechDt = DatabaseConnection.ExecuteQuery(
                "SELECT MechanicID, FullName, Specialization, Status FROM dbo.MECHANIC ORDER BY FullName ASC;");
            foreach (DataRow r in mechDt.Rows)
            {
                _cmbMechanic.Items.Add(new ComboItem(
                    Convert.ToInt32(r["MechanicID"]),
                    $"{r["FullName"]} ({r["Status"]})"));
            }
            _cmbMechanic.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            _suppressCustomerCascade = false;
            UiTheme.ShowError($"Unable to load form dropdowns.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadVehiclesForCustomer(int customerId, int? selectVehicleId = null)
    {
        try
        {
            _cmbVehicle.Items.Clear();
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT VehicleID, LicensePlate, Make, Model, Year
                FROM dbo.VEHICLE
                WHERE CustomerID = @CustomerID
                ORDER BY LicensePlate ASC;
                """,
                DatabaseConnection.Param("@CustomerID", customerId));

            int idxToSelect = 0;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DataRow r = dt.Rows[i];
                int vid = Convert.ToInt32(r["VehicleID"]);
                _cmbVehicle.Items.Add(new ComboItem(vid, $"{r["LicensePlate"]} — {r["Make"]} {r["Model"]} ({r["Year"]})"));
                if (selectVehicleId.HasValue && vid == selectVehicleId.Value)
                    idxToSelect = i;
            }
            if (_cmbVehicle.Items.Count > 0)
                _cmbVehicle.SelectedIndex = idxToSelect;
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load customer vehicles.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadBookings()
    {
        try
        {
            string search = _txtSearch.Text.Trim();
            string statusFilter = _cmbFilterStatus.SelectedItem?.ToString() ?? "All";

            string sql =
                """
                SELECT
                    b.BookingID,
                    'JC-' + RIGHT('0000' + CAST(b.BookingID AS VARCHAR(10)), 4) AS JobCard,
                    b.CustomerID,
                    c.FullName AS Customer,
                    b.VehicleID,
                    v.LicensePlate + ' ' + v.Make + ' ' + v.Model AS Vehicle,
                    b.ServiceID,
                    s.ServiceName AS Service,
                    b.MechanicID,
                    ISNULL(m.FullName, N'Unassigned') AS Mechanic,
                    b.BookingDate,
                    b.Status,
                    CASE
                        WHEN bl.BillID IS NOT NULL THEN N'Billed (#' + CAST(bl.BillID AS VARCHAR(10)) + N')'
                        WHEN b.Status = N'Completed' THEN N'Ready to Bill'
                        ELSE N'—'
                    END AS Billing,
                    b.Notes
                FROM dbo.BOOKING b
                INNER JOIN dbo.CUSTOMER c ON b.CustomerID = c.CustomerID
                INNER JOIN dbo.VEHICLE  v ON b.VehicleID  = v.VehicleID
                INNER JOIN dbo.SERVICE  s ON b.ServiceID  = s.ServiceID
                LEFT  JOIN dbo.MECHANIC m ON b.MechanicID = m.MechanicID
                LEFT  JOIN dbo.BILL    bl ON b.BookingID  = bl.BookingID
                WHERE (@StatusFilter = N'All' OR b.Status = @StatusFilter)
                  AND (@Search = N''
                    OR c.FullName LIKE @Like
                    OR v.LicensePlate LIKE @Like
                    OR s.ServiceName LIKE @Like
                    OR ISNULL(m.FullName, N'') LIKE @Like)
                ORDER BY b.BookingID DESC;
                """;

            DataTable dt = DatabaseConnection.ExecuteQuery(sql,
                DatabaseConnection.Param("@StatusFilter", statusFilter),
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"));

            _grid.DataSource = dt;
            string[] hiddenCols = ["BookingID", "CustomerID", "VehicleID", "ServiceID", "MechanicID", "Notes"];
            foreach (string col in hiddenCols)
            {
                if (_grid.Columns.Contains(col))
                    _grid.Columns[col]!.Visible = false;
            }
            if (_grid.Columns.Contains("BookingDate"))
                _grid.Columns["BookingDate"]!.DefaultCellStyle.Format = "dd MMM yyyy";
            if (_grid.Columns.Contains("JobCard"))
                _grid.Columns["JobCard"]!.FillWeight = 58;
            if (_grid.Columns.Contains("Status"))
                _grid.Columns["Status"]!.FillWeight = 68;
            if (_grid.Columns.Contains("Billing"))
                _grid.Columns["Billing"]!.FillWeight = 72;

            _lblCount.Text = $"{dt.Rows.Count} booking(s)";
            UpdateBillingButtonState();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load bookings.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0) return;
        string colName = _grid.Columns[e.ColumnIndex].Name;
        if (colName == "Status")
        {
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
        else if (colName == "Billing")
        {
            string val = Convert.ToString(e.Value) ?? "";
            if (val == "Ready to Bill")
            {
                e.CellStyle!.ForeColor = UiTheme.Primary;
                e.CellStyle.Font = UiTheme.LabelBoldFont;
            }
            else if (val.StartsWith("Billed"))
            {
                e.CellStyle!.ForeColor = UiTheme.SuccessDark;
                e.CellStyle.Font = UiTheme.LabelBoldFont;
            }
        }
    }

    private bool ValidateInput()
    {
        if (_cmbCustomer.SelectedItem is not ComboItem)
        {
            UiTheme.ShowWarning("Please select a customer.");
            return false;
        }
        if (_cmbVehicle.SelectedItem is not ComboItem)
        {
            UiTheme.ShowWarning("Selected customer has no registered vehicles. Please add a vehicle first.");
            return false;
        }
        if (_cmbService.SelectedItem is not ComboItem)
        {
            UiTheme.ShowWarning("Please select a service type.");
            return false;
        }
        return true;
    }

    private void BtnAdd_Click(object? sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        try
        {
            var cust = (ComboItem)_cmbCustomer.SelectedItem!;
            var veh = (ComboItem)_cmbVehicle.SelectedItem!;
            var svc = (ComboItem)_cmbService.SelectedItem!;
            int mechId = (_cmbMechanic.SelectedItem as ComboItem)?.Id ?? 0;

            DatabaseConnection.ExecuteNonQuery(
                """
                INSERT INTO dbo.BOOKING (CustomerID, VehicleID, ServiceID, MechanicID, BookingDate, Status, Notes)
                VALUES (@CustomerID, @VehicleID, @ServiceID, @MechanicID, @BookingDate, @Status, @Notes);
                """,
                DatabaseConnection.Param("@CustomerID", cust.Id),
                DatabaseConnection.Param("@VehicleID", veh.Id),
                DatabaseConnection.Param("@ServiceID", svc.Id),
                DatabaseConnection.Param("@MechanicID", mechId == 0 ? null : mechId),
                DatabaseConnection.Param("@BookingDate", _dtpBookingDate.Value.Date),
                DatabaseConnection.Param("@Status", _cmbStatus.SelectedItem?.ToString() ?? "Pending"),
                DatabaseConnection.Param("@Notes", string.IsNullOrWhiteSpace(_txtNotes.Text) ? null : _txtNotes.Text.Trim()));

            UiTheme.ShowInfo("Service booking created successfully.");
            ClearFields();
            LoadBookings();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to create booking.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnUpdate_Click(object? sender, EventArgs e)
    {
        if (_selectedBookingId == null)
        {
            UiTheme.ShowWarning("Please select a booking to update.");
            return;
        }
        if (!ValidateInput()) return;
        try
        {
            var cust = (ComboItem)_cmbCustomer.SelectedItem!;
            var veh = (ComboItem)_cmbVehicle.SelectedItem!;
            var svc = (ComboItem)_cmbService.SelectedItem!;
            int mechId = (_cmbMechanic.SelectedItem as ComboItem)?.Id ?? 0;

            DatabaseConnection.ExecuteNonQuery(
                """
                UPDATE dbo.BOOKING
                SET CustomerID = @CustomerID, VehicleID = @VehicleID, ServiceID = @ServiceID,
                    MechanicID = @MechanicID, BookingDate = @BookingDate, Status = @Status, Notes = @Notes
                WHERE BookingID = @BookingID;
                """,
                DatabaseConnection.Param("@CustomerID", cust.Id),
                DatabaseConnection.Param("@VehicleID", veh.Id),
                DatabaseConnection.Param("@ServiceID", svc.Id),
                DatabaseConnection.Param("@MechanicID", mechId == 0 ? null : mechId),
                DatabaseConnection.Param("@BookingDate", _dtpBookingDate.Value.Date),
                DatabaseConnection.Param("@Status", _cmbStatus.SelectedItem?.ToString() ?? "Pending"),
                DatabaseConnection.Param("@Notes", string.IsNullOrWhiteSpace(_txtNotes.Text) ? null : _txtNotes.Text.Trim()),
                DatabaseConnection.Param("@BookingID", _selectedBookingId.Value));

            UiTheme.ShowInfo("Booking updated successfully.");
            LoadBookings();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update booking.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedBookingId == null)
        {
            UiTheme.ShowWarning("Please select a booking to delete.");
            return;
        }
        if (!UiTheme.Confirm($"Delete job card JC-{_selectedBookingId.Value:D4}?", "Confirm Delete"))
            return;

        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "DELETE FROM dbo.BOOKING WHERE BookingID = @BookingID;",
                DatabaseConnection.Param("@BookingID", _selectedBookingId.Value));

            UiTheme.ShowInfo("Booking deleted successfully.");
            ClearFields();
            LoadBookings();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            UiTheme.ShowWarning("Cannot delete this booking because an invoice has already been generated for it.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to delete booking.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnBill_Click(object? sender, EventArgs e)
    {
        if (_selectedBookingId.HasValue && _onProceedToBilling != null)
            _onProceedToBilling(_selectedBookingId.Value);
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["BookingID"].Value == null)
        {
            _btnBill.Enabled = false;
            return;
        }

        var row = _grid.CurrentRow;
        _selectedBookingId = Convert.ToInt32(row.Cells["BookingID"].Value);

        int customerId = Convert.ToInt32(row.Cells["CustomerID"].Value);
        int vehicleId = Convert.ToInt32(row.Cells["VehicleID"].Value);
        int serviceId = Convert.ToInt32(row.Cells["ServiceID"].Value);
        int mechId = row.Cells["MechanicID"].Value == DBNull.Value ? 0 : Convert.ToInt32(row.Cells["MechanicID"].Value);

        _suppressCustomerCascade = true;
        SelectComboById(_cmbCustomer, customerId);
        _suppressCustomerCascade = false;
        LoadVehiclesForCustomer(customerId, vehicleId);

        SelectComboById(_cmbService, serviceId);
        SelectComboById(_cmbMechanic, mechId);

        _dtpBookingDate.Value = Convert.ToDateTime(row.Cells["BookingDate"].Value);
        string status = Convert.ToString(row.Cells["Status"].Value) ?? "Pending";
        int statusIdx = _cmbStatus.Items.IndexOf(status);
        _cmbStatus.SelectedIndex = statusIdx >= 0 ? statusIdx : 0;
        _txtNotes.Text = Convert.ToString(row.Cells["Notes"].Value) ?? "";

        UpdateBillingButtonState();
    }

    private void UpdateBillingButtonState()
    {
        if (_grid.CurrentRow == null || _onProceedToBilling == null)
        {
            _btnBill.Enabled = false;
            return;
        }
        string billing = Convert.ToString(_grid.CurrentRow.Cells["Billing"].Value) ?? "";
        _btnBill.Enabled = billing == "Ready to Bill";
    }

    private static void SelectComboById(ComboBox cmb, int id)
    {
        for (int i = 0; i < cmb.Items.Count; i++)
        {
            if (cmb.Items[i] is ComboItem ci && ci.Id == id)
            {
                cmb.SelectedIndex = i;
                return;
            }
        }
        if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
    }

    private void ClearFields()
    {
        _selectedBookingId = null;
        _dtpBookingDate.Value = DateTime.Today;
        _cmbStatus.SelectedIndex = 0;
        _txtNotes.Clear();
        _btnBill.Enabled = false;
        _grid.ClearSelection();
    }
}

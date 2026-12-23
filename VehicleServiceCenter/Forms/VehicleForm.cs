using System.Data;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;
using VehicleServiceCenter.Models;

namespace VehicleServiceCenter.Forms;

public class VehicleForm : Form
{
    private readonly ComboBox _cmbOwner;
    private readonly TextBox _txtPlate;
    private readonly TextBox _txtMake;
    private readonly TextBox _txtModel;
    private readonly NumericUpDown _numYear;
    private readonly TextBox _txtVin;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private readonly Label _lblCount;

    private int? _selectedVehicleId;

    public VehicleForm()
    {
        Text = "Vehicle Management";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Vehicle Management", "Register customer vehicles, license plates, models, and VIN details.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var formCard = UiTheme.CreateCard(new Padding(18));
        formCard.Dock = DockStyle.Left;
        formCard.Width = 340;

        var formTitle = new Label
        {
            Text = "Vehicle Details",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, 16),
            AutoSize = true
        };

        int y = 50;
        var lblOwner = UiTheme.CreateFieldLabel("Owner (Customer) *");
        lblOwner.Location = new Point(18, y);
        _cmbOwner = UiTheme.CreateComboBox();
        _cmbOwner.Location = new Point(18, y + 22);
        _cmbOwner.Width = 300;

        y += 58;
        var lblPlate = UiTheme.CreateFieldLabel("License Plate *");
        lblPlate.Location = new Point(18, y);
        _txtPlate = UiTheme.CreateTextBox();
        _txtPlate.Location = new Point(18, y + 22);
        _txtPlate.Width = 300;
        _txtPlate.CharacterCasing = CharacterCasing.Upper;

        y += 58;
        var lblMake = UiTheme.CreateFieldLabel("Make / Brand *");
        lblMake.Location = new Point(18, y);
        _txtMake = UiTheme.CreateTextBox();
        _txtMake.Location = new Point(18, y + 22);
        _txtMake.Width = 144;

        var lblModel = UiTheme.CreateFieldLabel("Model *");
        lblModel.Location = new Point(174, y);
        _txtModel = UiTheme.CreateTextBox();
        _txtModel.Location = new Point(174, y + 22);
        _txtModel.Width = 144;

        y += 58;
        var lblYear = UiTheme.CreateFieldLabel("Model Year *");
        lblYear.Location = new Point(18, y);
        _numYear = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(18, y + 22),
            Width = 110,
            Minimum = 1980,
            Maximum = DateTime.Now.Year + 1,
            Value = DateTime.Now.Year
        };

        var lblVin = UiTheme.CreateFieldLabel("VIN / Chassis No.");
        lblVin.Location = new Point(140, y);
        _txtVin = UiTheme.CreateTextBox();
        _txtVin.Location = new Point(140, y + 22);
        _txtVin.Width = 178;
        _txtVin.CharacterCasing = CharacterCasing.Upper;

        y += 68;
        var btnAdd = UiTheme.CreateButton("Add", UiTheme.Primary, width: 145, height: 36);
        btnAdd.Location = new Point(18, y);
        btnAdd.Click += BtnAdd_Click;

        var btnUpdate = UiTheme.CreateButton("Update", UiTheme.Success, width: 145, height: 36);
        btnUpdate.Location = new Point(173, y);
        btnUpdate.Click += BtnUpdate_Click;

        y += 46;
        var btnDelete = UiTheme.CreateButton("Delete", UiTheme.Danger, width: 145, height: 36);
        btnDelete.Location = new Point(18, y);
        btnDelete.Click += BtnDelete_Click;

        var btnClear = UiTheme.CreateButton("Clear", UiTheme.Secondary, width: 145, height: 36);
        btnClear.Location = new Point(173, y);
        btnClear.Click += (_, _) => ClearFields();

        formCard.Controls.AddRange([
            formTitle, lblOwner, _cmbOwner, lblPlate, _txtPlate,
            lblMake, _txtMake, lblModel, _txtModel,
            lblYear, _numYear, lblVin, _txtVin,
            btnAdd, btnUpdate, btnDelete, btnClear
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
        _txtSearch.Location = new Point(62, 6);
        _txtSearch.Width = 280;
        _txtSearch.PlaceholderText = "Plate, make, model, VIN, or owner...";
        _txtSearch.TextChanged += (_, _) => LoadVehicles(_txtSearch.Text.Trim());

        var btnRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 92, height: 30);
        btnRefresh.Location = new Point(352, 5);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            LoadOwners();
            LoadVehicles();
        };

        _lblCount = new Label
        {
            Text = "0 vehicles",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextMuted,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Location = new Point(toolbar.Width - 100, 10)
        };
        toolbar.Resize += (_, _) => _lblCount.Left = toolbar.ClientSize.Width - _lblCount.Width;
        toolbar.Controls.AddRange([lblSearch, _txtSearch, btnRefresh, _lblCount]);

        _grid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_grid);
        _grid.SelectionChanged += Grid_SelectionChanged;

        gridCard.Controls.Add(_grid);
        gridCard.Controls.Add(toolbar);

        body.Controls.Add(gridCard);
        body.Controls.Add(spacer);
        body.Controls.Add(formCard);

        Controls.Add(body);
        Controls.Add(header);

        Load += (_, _) =>
        {
            LoadOwners();
            LoadVehicles();
        };
    }

    private void LoadOwners()
    {
        try
        {
            DataTable dt = DatabaseConnection.ExecuteQuery(
                "SELECT CustomerID, FullName, Phone FROM dbo.CUSTOMER ORDER BY FullName ASC;");

            var owners = dt.Rows.Cast<DataRow>().Select(r => new Customer
            {
                CustomerID = Convert.ToInt32(r["CustomerID"]),
                FullName = Convert.ToString(r["FullName"]) ?? "",
                Phone = Convert.ToString(r["Phone"]) ?? ""
            }).ToList();

            _cmbOwner.DataSource = null;
            _cmbOwner.DisplayMember = nameof(Customer.DisplayLabel);
            _cmbOwner.ValueMember = nameof(Customer.CustomerID);
            _cmbOwner.DataSource = owners;
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load owners.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadVehicles(string search = "")
    {
        try
        {
            string sql =
                """
                SELECT v.VehicleID, v.CustomerID, c.FullName AS Owner, v.LicensePlate, v.Make, v.Model, v.Year, v.VIN
                FROM dbo.VEHICLE v
                INNER JOIN dbo.CUSTOMER c ON v.CustomerID = c.CustomerID
                WHERE (@Search = N''
                    OR v.LicensePlate LIKE @Like
                    OR v.Make LIKE @Like
                    OR v.Model LIKE @Like
                    OR ISNULL(v.VIN, N'') LIKE @Like
                    OR c.FullName LIKE @Like)
                ORDER BY v.VehicleID DESC;
                """;

            DataTable dt = DatabaseConnection.ExecuteQuery(sql,
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"));

            _grid.DataSource = dt;
            if (_grid.Columns.Contains("VehicleID"))
            {
                _grid.Columns["VehicleID"]!.HeaderText = "ID";
                _grid.Columns["VehicleID"]!.FillWeight = 32;
            }
            if (_grid.Columns.Contains("CustomerID"))
                _grid.Columns["CustomerID"]!.Visible = false;
            if (_grid.Columns.Contains("Year"))
                _grid.Columns["Year"]!.FillWeight = 48;

            _lblCount.Text = $"{dt.Rows.Count} vehicle(s)";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load vehicles.\n\n{ex.Message}", "Database Error");
        }
    }

    private bool ValidateInput()
    {
        if (_cmbOwner.SelectedValue == null)
        {
            UiTheme.ShowWarning("Please select a registered owner.");
            return false;
        }
        if (string.IsNullOrWhiteSpace(_txtPlate.Text))
        {
            UiTheme.ShowWarning("License plate is required.");
            _txtPlate.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(_txtMake.Text) || string.IsNullOrWhiteSpace(_txtModel.Text))
        {
            UiTheme.ShowWarning("Both Make and Model are required.");
            return false;
        }
        return true;
    }

    private void BtnAdd_Click(object? sender, EventArgs e)
    {
        if (!ValidateInput()) return;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                """
                INSERT INTO dbo.VEHICLE (CustomerID, LicensePlate, Make, Model, Year, VIN)
                VALUES (@CustomerID, @Plate, @Make, @Model, @Year, @VIN);
                """,
                DatabaseConnection.Param("@CustomerID", Convert.ToInt32(_cmbOwner.SelectedValue)),
                DatabaseConnection.Param("@Plate", _txtPlate.Text.Trim()),
                DatabaseConnection.Param("@Make", _txtMake.Text.Trim()),
                DatabaseConnection.Param("@Model", _txtModel.Text.Trim()),
                DatabaseConnection.Param("@Year", (int)_numYear.Value),
                DatabaseConnection.Param("@VIN", string.IsNullOrWhiteSpace(_txtVin.Text) ? null : _txtVin.Text.Trim()));

            UiTheme.ShowInfo("Vehicle registered successfully.");
            ClearFields();
            LoadVehicles(_txtSearch.Text.Trim());
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            UiTheme.ShowWarning("A vehicle with this license plate already exists.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to register vehicle.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnUpdate_Click(object? sender, EventArgs e)
    {
        if (_selectedVehicleId == null)
        {
            UiTheme.ShowWarning("Please select a vehicle to update.");
            return;
        }
        if (!ValidateInput()) return;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                """
                UPDATE dbo.VEHICLE
                SET CustomerID = @CustomerID, LicensePlate = @Plate, Make = @Make, Model = @Model, Year = @Year, VIN = @VIN
                WHERE VehicleID = @VehicleID;
                """,
                DatabaseConnection.Param("@CustomerID", Convert.ToInt32(_cmbOwner.SelectedValue)),
                DatabaseConnection.Param("@Plate", _txtPlate.Text.Trim()),
                DatabaseConnection.Param("@Make", _txtMake.Text.Trim()),
                DatabaseConnection.Param("@Model", _txtModel.Text.Trim()),
                DatabaseConnection.Param("@Year", (int)_numYear.Value),
                DatabaseConnection.Param("@VIN", string.IsNullOrWhiteSpace(_txtVin.Text) ? null : _txtVin.Text.Trim()),
                DatabaseConnection.Param("@VehicleID", _selectedVehicleId.Value));

            UiTheme.ShowInfo("Vehicle updated successfully.");
            ClearFields();
            LoadVehicles(_txtSearch.Text.Trim());
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            UiTheme.ShowWarning("Another vehicle with this license plate already exists.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update vehicle.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedVehicleId == null)
        {
            UiTheme.ShowWarning("Please select a vehicle to delete.");
            return;
        }
        if (!UiTheme.Confirm($"Delete vehicle '{_txtPlate.Text.Trim()}'?", "Confirm Delete"))
            return;

        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "DELETE FROM dbo.VEHICLE WHERE VehicleID = @VehicleID;",
                DatabaseConnection.Param("@VehicleID", _selectedVehicleId.Value));

            UiTheme.ShowInfo("Vehicle deleted successfully.");
            ClearFields();
            LoadVehicles(_txtSearch.Text.Trim());
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            UiTheme.ShowWarning("Cannot delete this vehicle because it is linked to existing service bookings.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to delete vehicle.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["VehicleID"].Value == null)
            return;

        var row = _grid.CurrentRow;
        _selectedVehicleId = Convert.ToInt32(row.Cells["VehicleID"].Value);
        _cmbOwner.SelectedValue = Convert.ToInt32(row.Cells["CustomerID"].Value);
        _txtPlate.Text = Convert.ToString(row.Cells["LicensePlate"].Value) ?? "";
        _txtMake.Text = Convert.ToString(row.Cells["Make"].Value) ?? "";
        _txtModel.Text = Convert.ToString(row.Cells["Model"].Value) ?? "";
        int year = Convert.ToInt32(row.Cells["Year"].Value);
        _numYear.Value = Math.Clamp(year, (int)_numYear.Minimum, (int)_numYear.Maximum);
        _txtVin.Text = Convert.ToString(row.Cells["VIN"].Value) ?? "";
    }

    private void ClearFields()
    {
        _selectedVehicleId = null;
        _txtPlate.Clear();
        _txtMake.Clear();
        _txtModel.Clear();
        _numYear.Value = DateTime.Now.Year;
        _txtVin.Clear();
        _grid.ClearSelection();
        _txtPlate.Focus();
    }
}

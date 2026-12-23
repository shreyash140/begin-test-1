using System.Data;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class ServiceForm : Form
{
    private readonly TextBox _txtServiceName;
    private readonly NumericUpDown _numBasePrice;
    private readonly TextBox _txtDescription;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private readonly Label _lblCount;

    private int? _selectedServiceId;

    public ServiceForm()
    {
        Text = "Service Catalog";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Service Catalog", "Configure available maintenance services and standard base labor pricing.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var formCard = UiTheme.CreateCard(new Padding(18));
        formCard.Dock = DockStyle.Left;
        formCard.Width = 330;

        var formTitle = new Label
        {
            Text = "Service Details",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, 16),
            AutoSize = true
        };

        int y = 52;
        var lblName = UiTheme.CreateFieldLabel("Service Name *");
        lblName.Location = new Point(18, y);
        _txtServiceName = UiTheme.CreateTextBox();
        _txtServiceName.Location = new Point(18, y + 22);
        _txtServiceName.Width = 290;

        y += 62;
        var lblPrice = UiTheme.CreateFieldLabel("Base Price (₹) *");
        lblPrice.Location = new Point(18, y);
        _numBasePrice = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(18, y + 22),
            Width = 290,
            DecimalPlaces = 2,
            Minimum = 0,
            Maximum = 500000,
            Increment = 50,
            ThousandsSeparator = true
        };

        y += 62;
        var lblDesc = UiTheme.CreateFieldLabel("Description");
        lblDesc.Location = new Point(18, y);
        _txtDescription = UiTheme.CreateTextBox(multiline: true, height: 100);
        _txtDescription.Location = new Point(18, y + 22);
        _txtDescription.Width = 290;
        _txtDescription.ScrollBars = ScrollBars.Vertical;

        y += 138;
        var btnAdd = UiTheme.CreateButton("Add", UiTheme.Primary, width: 140, height: 36);
        btnAdd.Location = new Point(18, y);
        btnAdd.Click += BtnAdd_Click;

        var btnUpdate = UiTheme.CreateButton("Update", UiTheme.Success, width: 140, height: 36);
        btnUpdate.Location = new Point(168, y);
        btnUpdate.Click += BtnUpdate_Click;

        y += 46;
        var btnDelete = UiTheme.CreateButton("Delete", UiTheme.Danger, width: 140, height: 36);
        btnDelete.Location = new Point(18, y);
        btnDelete.Click += BtnDelete_Click;

        var btnClear = UiTheme.CreateButton("Clear", UiTheme.Secondary, width: 140, height: 36);
        btnClear.Location = new Point(168, y);
        btnClear.Click += (_, _) => ClearFields();

        formCard.Controls.AddRange([
            formTitle, lblName, _txtServiceName, lblPrice, _numBasePrice,
            lblDesc, _txtDescription, btnAdd, btnUpdate, btnDelete, btnClear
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
        _txtSearch.PlaceholderText = "Search service name or description...";
        _txtSearch.TextChanged += (_, _) => LoadServices(_txtSearch.Text.Trim());

        var btnRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 92, height: 30);
        btnRefresh.Location = new Point(352, 5);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            LoadServices();
        };

        _lblCount = new Label
        {
            Text = "0 services",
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

        Load += (_, _) => LoadServices();
    }

    private void LoadServices(string search = "")
    {
        try
        {
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT ServiceID, ServiceName, Description, BasePrice
                FROM dbo.SERVICE
                WHERE (@Search = N'' OR ServiceName LIKE @Like OR ISNULL(Description, N'') LIKE @Like)
                ORDER BY ServiceName ASC;
                """,
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"));

            _grid.DataSource = dt;
            if (_grid.Columns.Contains("ServiceID"))
            {
                _grid.Columns["ServiceID"]!.HeaderText = "ID";
                _grid.Columns["ServiceID"]!.FillWeight = 30;
            }
            if (_grid.Columns.Contains("BasePrice"))
            {
                _grid.Columns["BasePrice"]!.HeaderText = "Base Price (₹)";
                _grid.Columns["BasePrice"]!.DefaultCellStyle.Format = "N2";
                _grid.Columns["BasePrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                _grid.Columns["BasePrice"]!.FillWeight = 60;
            }
            if (_grid.Columns.Contains("Description"))
                _grid.Columns["Description"]!.FillWeight = 160;

            _lblCount.Text = $"{dt.Rows.Count} service(s)";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load services.\n\n{ex.Message}", "Database Error");
        }
    }

    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(_txtServiceName.Text))
        {
            UiTheme.ShowWarning("Service name is required.");
            _txtServiceName.Focus();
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
                INSERT INTO dbo.SERVICE (ServiceName, Description, BasePrice)
                VALUES (@Name, @Desc, @Price);
                """,
                DatabaseConnection.Param("@Name", _txtServiceName.Text.Trim()),
                DatabaseConnection.Param("@Desc", string.IsNullOrWhiteSpace(_txtDescription.Text) ? null : _txtDescription.Text.Trim()),
                DatabaseConnection.Param("@Price", _numBasePrice.Value));

            UiTheme.ShowInfo("Service added successfully.");
            ClearFields();
            LoadServices(_txtSearch.Text.Trim());
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to add service.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnUpdate_Click(object? sender, EventArgs e)
    {
        if (_selectedServiceId == null)
        {
            UiTheme.ShowWarning("Please select a service to update.");
            return;
        }
        if (!ValidateInput()) return;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                """
                UPDATE dbo.SERVICE
                SET ServiceName = @Name, Description = @Desc, BasePrice = @Price
                WHERE ServiceID = @ServiceID;
                """,
                DatabaseConnection.Param("@Name", _txtServiceName.Text.Trim()),
                DatabaseConnection.Param("@Desc", string.IsNullOrWhiteSpace(_txtDescription.Text) ? null : _txtDescription.Text.Trim()),
                DatabaseConnection.Param("@Price", _numBasePrice.Value),
                DatabaseConnection.Param("@ServiceID", _selectedServiceId.Value));

            UiTheme.ShowInfo("Service updated successfully.");
            ClearFields();
            LoadServices(_txtSearch.Text.Trim());
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update service.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedServiceId == null)
        {
            UiTheme.ShowWarning("Please select a service to delete.");
            return;
        }
        if (!UiTheme.Confirm($"Delete service '{_txtServiceName.Text.Trim()}'?", "Confirm Delete"))
            return;

        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "DELETE FROM dbo.SERVICE WHERE ServiceID = @ServiceID;",
                DatabaseConnection.Param("@ServiceID", _selectedServiceId.Value));

            UiTheme.ShowInfo("Service deleted successfully.");
            ClearFields();
            LoadServices(_txtSearch.Text.Trim());
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            UiTheme.ShowWarning("Cannot delete this service because it is referenced by existing bookings.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to delete service.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["ServiceID"].Value == null)
            return;

        var row = _grid.CurrentRow;
        _selectedServiceId = Convert.ToInt32(row.Cells["ServiceID"].Value);
        _txtServiceName.Text = Convert.ToString(row.Cells["ServiceName"].Value) ?? "";
        _txtDescription.Text = Convert.ToString(row.Cells["Description"].Value) ?? "";
        decimal price = Convert.ToDecimal(row.Cells["BasePrice"].Value);
        _numBasePrice.Value = Math.Clamp(price, _numBasePrice.Minimum, _numBasePrice.Maximum);
    }

    private void ClearFields()
    {
        _selectedServiceId = null;
        _txtServiceName.Clear();
        _txtDescription.Clear();
        _numBasePrice.Value = 0;
        _grid.ClearSelection();
        _txtServiceName.Focus();
    }
}

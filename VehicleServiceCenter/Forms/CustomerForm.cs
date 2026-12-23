using System.Data;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class CustomerForm : Form
{
    private readonly TextBox _txtFullName;
    private readonly TextBox _txtPhone;
    private readonly TextBox _txtEmail;
    private readonly TextBox _txtAddress;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private readonly Label _lblCount;

    private int? _selectedCustomerId;

    public CustomerForm()
    {
        Text = "Customer Management";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Customer Management", "Register, edit, search, and maintain customer contact profiles.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        // Left entry card
        var formCard = UiTheme.CreateCard(new Padding(18));
        formCard.Dock = DockStyle.Left;
        formCard.Width = 330;

        var formTitle = new Label
        {
            Text = "Customer Details",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, 16),
            AutoSize = true
        };

        int y = 52;
        var lblName = UiTheme.CreateFieldLabel("Full Name *");
        lblName.Location = new Point(18, y);
        _txtFullName = UiTheme.CreateTextBox();
        _txtFullName.Location = new Point(18, y + 22);
        _txtFullName.Width = 290;

        y += 62;
        var lblPhone = UiTheme.CreateFieldLabel("Phone Number *");
        lblPhone.Location = new Point(18, y);
        _txtPhone = UiTheme.CreateTextBox();
        _txtPhone.Location = new Point(18, y + 22);
        _txtPhone.Width = 290;

        y += 62;
        var lblEmail = UiTheme.CreateFieldLabel("Email Address");
        lblEmail.Location = new Point(18, y);
        _txtEmail = UiTheme.CreateTextBox();
        _txtEmail.Location = new Point(18, y + 22);
        _txtEmail.Width = 290;

        y += 62;
        var lblAddr = UiTheme.CreateFieldLabel("Address");
        lblAddr.Location = new Point(18, y);
        _txtAddress = UiTheme.CreateTextBox(multiline: true, height: 74);
        _txtAddress.Location = new Point(18, y + 22);
        _txtAddress.Width = 290;
        _txtAddress.ScrollBars = ScrollBars.Vertical;

        y += 112;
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
            formTitle, lblName, _txtFullName, lblPhone, _txtPhone,
            lblEmail, _txtEmail, lblAddr, _txtAddress,
            btnAdd, btnUpdate, btnDelete, btnClear
        ]);

        // Spacer
        var spacer = new Panel { Dock = DockStyle.Left, Width = 16 };

        // Right grid card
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
        _txtSearch.PlaceholderText = "Filter by name, phone, or email...";
        _txtSearch.TextChanged += (_, _) => LoadCustomers(_txtSearch.Text.Trim());

        var btnRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 92, height: 30);
        btnRefresh.Location = new Point(352, 5);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            LoadCustomers();
        };

        _lblCount = new Label
        {
            Text = "0 customers",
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

        Load += (_, _) => LoadCustomers();
    }

    private void LoadCustomers(string search = "")
    {
        try
        {
            string sql =
                """
                SELECT CustomerID, FullName, Phone, Email, Address, CreatedDate
                FROM dbo.CUSTOMER
                WHERE (@Search = N'' OR FullName LIKE @Like OR Phone LIKE @Like OR ISNULL(Email, N'') LIKE @Like)
                ORDER BY CustomerID DESC;
                """;

            DataTable dt = DatabaseConnection.ExecuteQuery(sql,
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"));

            _grid.DataSource = dt;
            if (_grid.Columns.Contains("CustomerID"))
            {
                _grid.Columns["CustomerID"]!.HeaderText = "ID";
                _grid.Columns["CustomerID"]!.FillWeight = 35;
            }
            if (_grid.Columns.Contains("CreatedDate"))
            {
                _grid.Columns["CreatedDate"]!.HeaderText = "Registered";
                _grid.Columns["CreatedDate"]!.DefaultCellStyle.Format = "dd MMM yyyy";
                _grid.Columns["CreatedDate"]!.FillWeight = 70;
            }
            _lblCount.Text = $"{dt.Rows.Count} customer(s)";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load customers.\n\n{ex.Message}", "Database Error");
        }
    }

    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(_txtFullName.Text))
        {
            UiTheme.ShowWarning("Customer full name is required.");
            _txtFullName.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(_txtPhone.Text))
        {
            UiTheme.ShowWarning("Customer phone number is required.");
            _txtPhone.Focus();
            return false;
        }
        if (!UiTheme.IsValidEmail(_txtEmail.Text))
        {
            UiTheme.ShowWarning("Please enter a valid email address.");
            _txtEmail.Focus();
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
                INSERT INTO dbo.CUSTOMER (FullName, Phone, Email, Address)
                VALUES (@FullName, @Phone, @Email, @Address);
                """,
                DatabaseConnection.Param("@FullName", _txtFullName.Text.Trim()),
                DatabaseConnection.Param("@Phone", _txtPhone.Text.Trim()),
                DatabaseConnection.Param("@Email", string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim()),
                DatabaseConnection.Param("@Address", string.IsNullOrWhiteSpace(_txtAddress.Text) ? null : _txtAddress.Text.Trim()));

            UiTheme.ShowInfo("Customer added successfully.");
            ClearFields();
            LoadCustomers(_txtSearch.Text.Trim());
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to add customer.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnUpdate_Click(object? sender, EventArgs e)
    {
        if (_selectedCustomerId == null)
        {
            UiTheme.ShowWarning("Please select a customer from the list to update.");
            return;
        }
        if (!ValidateInput()) return;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                """
                UPDATE dbo.CUSTOMER
                SET FullName = @FullName, Phone = @Phone, Email = @Email, Address = @Address
                WHERE CustomerID = @CustomerID;
                """,
                DatabaseConnection.Param("@FullName", _txtFullName.Text.Trim()),
                DatabaseConnection.Param("@Phone", _txtPhone.Text.Trim()),
                DatabaseConnection.Param("@Email", string.IsNullOrWhiteSpace(_txtEmail.Text) ? null : _txtEmail.Text.Trim()),
                DatabaseConnection.Param("@Address", string.IsNullOrWhiteSpace(_txtAddress.Text) ? null : _txtAddress.Text.Trim()),
                DatabaseConnection.Param("@CustomerID", _selectedCustomerId.Value));

            UiTheme.ShowInfo("Customer updated successfully.");
            ClearFields();
            LoadCustomers(_txtSearch.Text.Trim());
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update customer.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedCustomerId == null)
        {
            UiTheme.ShowWarning("Please select a customer to delete.");
            return;
        }
        if (!UiTheme.Confirm($"Delete customer '{_txtFullName.Text.Trim()}'?", "Confirm Delete"))
            return;

        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "DELETE FROM dbo.CUSTOMER WHERE CustomerID = @CustomerID;",
                DatabaseConnection.Param("@CustomerID", _selectedCustomerId.Value));

            UiTheme.ShowInfo("Customer deleted successfully.");
            ClearFields();
            LoadCustomers(_txtSearch.Text.Trim());
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            UiTheme.ShowWarning("Cannot delete this customer because they have registered vehicles or service bookings.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to delete customer.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["CustomerID"].Value == null)
            return;

        var row = _grid.CurrentRow;
        _selectedCustomerId = Convert.ToInt32(row.Cells["CustomerID"].Value);
        _txtFullName.Text = Convert.ToString(row.Cells["FullName"].Value) ?? "";
        _txtPhone.Text = Convert.ToString(row.Cells["Phone"].Value) ?? "";
        _txtEmail.Text = Convert.ToString(row.Cells["Email"].Value) ?? "";
        _txtAddress.Text = Convert.ToString(row.Cells["Address"].Value) ?? "";
    }

    private void ClearFields()
    {
        _selectedCustomerId = null;
        _txtFullName.Clear();
        _txtPhone.Clear();
        _txtEmail.Clear();
        _txtAddress.Clear();
        _grid.ClearSelection();
        _txtFullName.Focus();
    }
}

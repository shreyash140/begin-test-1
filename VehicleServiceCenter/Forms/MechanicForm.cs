using System.Data;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class MechanicForm : Form
{
    private readonly TextBox _txtFullName;
    private readonly TextBox _txtSpecialization;
    private readonly TextBox _txtPhone;
    private readonly ComboBox _cmbStatus;
    private readonly TextBox _txtSearch;
    private readonly DataGridView _grid;
    private readonly Label _lblCount;

    private int? _selectedMechanicId;

    public MechanicForm()
    {
        Text = "Mechanic Management";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Mechanic Management", "Track technicians, specialties, availability status, and active job workloads.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var formCard = UiTheme.CreateCard(new Padding(18));
        formCard.Dock = DockStyle.Left;
        formCard.Width = 330;

        var formTitle = new Label
        {
            Text = "Mechanic Details",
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
        var lblSpec = UiTheme.CreateFieldLabel("Specialization *");
        lblSpec.Location = new Point(18, y);
        _txtSpecialization = UiTheme.CreateTextBox();
        _txtSpecialization.Location = new Point(18, y + 22);
        _txtSpecialization.Width = 290;

        y += 62;
        var lblPhone = UiTheme.CreateFieldLabel("Phone Number *");
        lblPhone.Location = new Point(18, y);
        _txtPhone = UiTheme.CreateTextBox();
        _txtPhone.Location = new Point(18, y + 22);
        _txtPhone.Width = 290;

        y += 62;
        var lblStatus = UiTheme.CreateFieldLabel("Availability Status *");
        lblStatus.Location = new Point(18, y);
        _cmbStatus = UiTheme.CreateComboBox();
        _cmbStatus.Location = new Point(18, y + 22);
        _cmbStatus.Width = 290;
        _cmbStatus.Items.AddRange(["Available", "Busy", "On Leave"]);
        _cmbStatus.SelectedIndex = 0;

        y += 72;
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
            formTitle, lblName, _txtFullName, lblSpec, _txtSpecialization,
            lblPhone, _txtPhone, lblStatus, _cmbStatus,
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
        _txtSearch.PlaceholderText = "Search name, specialty, or status...";
        _txtSearch.TextChanged += (_, _) => LoadMechanics(_txtSearch.Text.Trim());

        var btnRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 92, height: 30);
        btnRefresh.Location = new Point(352, 5);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            LoadMechanics();
        };

        _lblCount = new Label
        {
            Text = "0 mechanics",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextMuted,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Location = new Point(toolbar.Width - 110, 10)
        };
        toolbar.Resize += (_, _) => _lblCount.Left = toolbar.ClientSize.Width - _lblCount.Width;
        toolbar.Controls.AddRange([lblSearch, _txtSearch, btnRefresh, _lblCount]);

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

        Load += (_, _) => LoadMechanics();
    }

    private void LoadMechanics(string search = "")
    {
        try
        {
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT
                    m.MechanicID,
                    m.FullName,
                    m.Specialization,
                    m.Phone,
                    m.Status,
                    COUNT(CASE WHEN b.Status IN (N'Pending', N'In Progress') THEN 1 END) AS ActiveJobs
                FROM dbo.MECHANIC m
                LEFT JOIN dbo.BOOKING b ON m.MechanicID = b.MechanicID
                WHERE (@Search = N''
                    OR m.FullName LIKE @Like
                    OR m.Specialization LIKE @Like
                    OR m.Status LIKE @Like)
                GROUP BY m.MechanicID, m.FullName, m.Specialization, m.Phone, m.Status
                ORDER BY m.MechanicID DESC;
                """,
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"));

            _grid.DataSource = dt;
            if (_grid.Columns.Contains("MechanicID"))
            {
                _grid.Columns["MechanicID"]!.HeaderText = "ID";
                _grid.Columns["MechanicID"]!.FillWeight = 32;
            }
            if (_grid.Columns.Contains("ActiveJobs"))
            {
                _grid.Columns["ActiveJobs"]!.HeaderText = "Active Jobs";
                _grid.Columns["ActiveJobs"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                _grid.Columns["ActiveJobs"]!.FillWeight = 58;
            }

            _lblCount.Text = $"{dt.Rows.Count} mechanic(s)";
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load mechanics.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "Status") return;
        string status = Convert.ToString(e.Value) ?? "";
        switch (status)
        {
            case "Available":
                e.CellStyle!.BackColor = UiTheme.SuccessBg;
                e.CellStyle.ForeColor = UiTheme.SuccessText;
                break;
            case "Busy":
                e.CellStyle!.BackColor = UiTheme.WarningBg;
                e.CellStyle.ForeColor = UiTheme.WarningText;
                break;
            default:
                e.CellStyle!.BackColor = UiTheme.CanvasBg;
                e.CellStyle.ForeColor = UiTheme.TextMuted;
                break;
        }
        e.CellStyle!.Font = UiTheme.LabelBoldFont;
    }

    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(_txtFullName.Text))
        {
            UiTheme.ShowWarning("Mechanic full name is required.");
            _txtFullName.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(_txtSpecialization.Text))
        {
            UiTheme.ShowWarning("Specialization is required.");
            _txtSpecialization.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(_txtPhone.Text))
        {
            UiTheme.ShowWarning("Phone number is required.");
            _txtPhone.Focus();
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
                INSERT INTO dbo.MECHANIC (FullName, Specialization, Phone, Status)
                VALUES (@Name, @Spec, @Phone, @Status);
                """,
                DatabaseConnection.Param("@Name", _txtFullName.Text.Trim()),
                DatabaseConnection.Param("@Spec", _txtSpecialization.Text.Trim()),
                DatabaseConnection.Param("@Phone", _txtPhone.Text.Trim()),
                DatabaseConnection.Param("@Status", _cmbStatus.SelectedItem?.ToString() ?? "Available"));

            UiTheme.ShowInfo("Mechanic added successfully.");
            ClearFields();
            LoadMechanics(_txtSearch.Text.Trim());
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to add mechanic.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnUpdate_Click(object? sender, EventArgs e)
    {
        if (_selectedMechanicId == null)
        {
            UiTheme.ShowWarning("Please select a mechanic to update.");
            return;
        }
        if (!ValidateInput()) return;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                """
                UPDATE dbo.MECHANIC
                SET FullName = @Name, Specialization = @Spec, Phone = @Phone, Status = @Status
                WHERE MechanicID = @MechanicID;
                """,
                DatabaseConnection.Param("@Name", _txtFullName.Text.Trim()),
                DatabaseConnection.Param("@Spec", _txtSpecialization.Text.Trim()),
                DatabaseConnection.Param("@Phone", _txtPhone.Text.Trim()),
                DatabaseConnection.Param("@Status", _cmbStatus.SelectedItem?.ToString() ?? "Available"),
                DatabaseConnection.Param("@MechanicID", _selectedMechanicId.Value));

            UiTheme.ShowInfo("Mechanic updated successfully.");
            ClearFields();
            LoadMechanics(_txtSearch.Text.Trim());
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update mechanic.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedMechanicId == null)
        {
            UiTheme.ShowWarning("Please select a mechanic to delete.");
            return;
        }
        if (!UiTheme.Confirm($"Delete mechanic '{_txtFullName.Text.Trim()}'?", "Confirm Delete"))
            return;

        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "DELETE FROM dbo.MECHANIC WHERE MechanicID = @MechanicID;",
                DatabaseConnection.Param("@MechanicID", _selectedMechanicId.Value));

            UiTheme.ShowInfo("Mechanic deleted successfully.");
            ClearFields();
            LoadMechanics(_txtSearch.Text.Trim());
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            UiTheme.ShowWarning("Cannot delete this mechanic because they are assigned to existing bookings.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to delete mechanic.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["MechanicID"].Value == null)
            return;

        var row = _grid.CurrentRow;
        _selectedMechanicId = Convert.ToInt32(row.Cells["MechanicID"].Value);
        _txtFullName.Text = Convert.ToString(row.Cells["FullName"].Value) ?? "";
        _txtSpecialization.Text = Convert.ToString(row.Cells["Specialization"].Value) ?? "";
        _txtPhone.Text = Convert.ToString(row.Cells["Phone"].Value) ?? "";
        string status = Convert.ToString(row.Cells["Status"].Value) ?? "Available";
        int idx = _cmbStatus.Items.IndexOf(status);
        _cmbStatus.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private void ClearFields()
    {
        _selectedMechanicId = null;
        _txtFullName.Clear();
        _txtSpecialization.Clear();
        _txtPhone.Clear();
        _cmbStatus.SelectedIndex = 0;
        _grid.ClearSelection();
        _txtFullName.Focus();
    }
}

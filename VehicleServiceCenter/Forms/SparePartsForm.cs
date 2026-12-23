using System.Data;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class SparePartsForm : Form
{
    private readonly TextBox _txtPartName;
    private readonly TextBox _txtPartNumber;
    private readonly NumericUpDown _numStock;
    private readonly NumericUpDown _numReorder;
    private readonly NumericUpDown _numUnitPrice;
    private readonly NumericUpDown _numRestockQty;
    private readonly TextBox _txtSearch;
    private readonly CheckBox _chkLowStockOnly;
    private readonly DataGridView _grid;
    private readonly Label _lblAlertBanner;
    private readonly Label _lblCount;

    private int? _selectedPartId;

    public SparePartsForm()
    {
        Text = "Spare Parts Inventory";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Spare Parts Inventory", "Manage stock levels, pricing, quick restocking, and automatic low-stock alerts.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var formCard = UiTheme.CreateCard(new Padding(18));
        formCard.Dock = DockStyle.Left;
        formCard.Width = 340;

        var formTitle = new Label
        {
            Text = "Part Details",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, 16),
            AutoSize = true
        };

        int y = 50;
        var lblName = UiTheme.CreateFieldLabel("Part Name *");
        lblName.Location = new Point(18, y);
        _txtPartName = UiTheme.CreateTextBox();
        _txtPartName.Location = new Point(18, y + 22);
        _txtPartName.Width = 300;

        y += 58;
        var lblNum = UiTheme.CreateFieldLabel("Part Number / SKU *");
        lblNum.Location = new Point(18, y);
        _txtPartNumber = UiTheme.CreateTextBox();
        _txtPartNumber.Location = new Point(18, y + 22);
        _txtPartNumber.Width = 300;
        _txtPartNumber.CharacterCasing = CharacterCasing.Upper;

        y += 58;
        var lblStock = UiTheme.CreateFieldLabel("Stock Qty *");
        lblStock.Location = new Point(18, y);
        _numStock = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(18, y + 22),
            Width = 142,
            Minimum = 0,
            Maximum = 100000
        };

        var lblReorder = UiTheme.CreateFieldLabel("Reorder Level *");
        lblReorder.Location = new Point(176, y);
        _numReorder = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(176, y + 22),
            Width = 142,
            Minimum = 0,
            Maximum = 10000,
            Value = 5
        };

        y += 58;
        var lblPrice = UiTheme.CreateFieldLabel("Unit Price (₹) *");
        lblPrice.Location = new Point(18, y);
        _numUnitPrice = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(18, y + 22),
            Width = 300,
            DecimalPlaces = 2,
            Minimum = 0,
            Maximum = 500000,
            Increment = 25,
            ThousandsSeparator = true
        };

        y += 66;
        var btnAdd = UiTheme.CreateButton("Add Part", UiTheme.Primary, width: 145, height: 35);
        btnAdd.Location = new Point(18, y);
        btnAdd.Click += BtnAdd_Click;

        var btnUpdate = UiTheme.CreateButton("Update", UiTheme.Success, width: 145, height: 35);
        btnUpdate.Location = new Point(173, y);
        btnUpdate.Click += BtnUpdate_Click;

        y += 44;
        var btnDelete = UiTheme.CreateButton("Delete", UiTheme.Danger, width: 145, height: 35);
        btnDelete.Location = new Point(18, y);
        btnDelete.Click += BtnDelete_Click;

        var btnClear = UiTheme.CreateButton("Clear", UiTheme.Secondary, width: 145, height: 35);
        btnClear.Location = new Point(173, y);
        btnClear.Click += (_, _) => ClearFields();

        // Quick restock box
        y += 56;
        var restockPanel = new Panel
        {
            Location = new Point(18, y),
            Size = new Size(300, 82),
            BackColor = UiTheme.CanvasBg,
            Padding = new Padding(12)
        };
        restockPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.BorderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, restockPanel.Width - 1, restockPanel.Height - 1);
        };
        var lblRestock = new Label
        {
            Text = "Quick Restock Selected Part",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(12, 10),
            AutoSize = true
        };
        _numRestockQty = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(12, 38),
            Width = 100,
            Minimum = 1,
            Maximum = 10000,
            Value = 10
        };
        var btnRestock = UiTheme.CreateButton("+ Add Stock", UiTheme.Warning, Color.White, width: 162, height: 30);
        btnRestock.Location = new Point(124, 35);
        btnRestock.Click += BtnRestock_Click;
        restockPanel.Controls.AddRange([lblRestock, _numRestockQty, btnRestock]);

        formCard.Controls.AddRange([
            formTitle, lblName, _txtPartName, lblNum, _txtPartNumber,
            lblStock, _numStock, lblReorder, _numReorder,
            lblPrice, _numUnitPrice, btnAdd, btnUpdate, btnDelete, btnClear, restockPanel
        ]);

        var spacer = new Panel { Dock = DockStyle.Left, Width = 16 };

        var gridCard = UiTheme.CreateCard(new Padding(16));
        gridCard.Dock = DockStyle.Fill;

        // Low-stock alert banner
        _lblAlertBanner = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 12, 0),
            Font = UiTheme.LabelBoldFont,
            BackColor = UiTheme.SuccessBg,
            ForeColor = UiTheme.SuccessText,
            Text = "All inventory levels look healthy."
        };

        var toolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
        var lblSearch = new Label
        {
            Text = "Search:",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(0, 13),
            AutoSize = true
        };
        _txtSearch = UiTheme.CreateTextBox();
        _txtSearch.Location = new Point(62, 10);
        _txtSearch.Width = 230;
        _txtSearch.PlaceholderText = "Part name or part number...";
        _txtSearch.TextChanged += (_, _) => LoadParts();

        _chkLowStockOnly = new CheckBox
        {
            Text = "Low stock only",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.WarningText,
            Location = new Point(308, 12),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
        _chkLowStockOnly.CheckedChanged += (_, _) => LoadParts();

        var btnRefresh = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 84, height: 30);
        btnRefresh.Location = new Point(442, 9);
        btnRefresh.Click += (_, _) =>
        {
            _txtSearch.Clear();
            _chkLowStockOnly.Checked = false;
            LoadParts();
        };

        _lblCount = new Label
        {
            Text = "0 parts",
            Font = UiTheme.LabelBoldFont,
            ForeColor = UiTheme.TextMuted,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            Location = new Point(toolbar.Width - 100, 14)
        };
        toolbar.Resize += (_, _) => _lblCount.Left = toolbar.ClientSize.Width - _lblCount.Width;
        toolbar.Controls.AddRange([lblSearch, _txtSearch, _chkLowStockOnly, btnRefresh, _lblCount]);

        _grid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_grid);
        _grid.SelectionChanged += Grid_SelectionChanged;
        _grid.CellFormatting += Grid_CellFormatting;

        gridCard.Controls.Add(_grid);
        gridCard.Controls.Add(toolbar);
        gridCard.Controls.Add(_lblAlertBanner);

        body.Controls.Add(gridCard);
        body.Controls.Add(spacer);
        body.Controls.Add(formCard);

        Controls.Add(body);
        Controls.Add(header);

        Load += (_, _) => LoadParts();
    }

    private void LoadParts()
    {
        try
        {
            string search = _txtSearch.Text.Trim();
            bool lowOnly = _chkLowStockOnly.Checked;

            string sql =
                """
                SELECT
                    PartID,
                    PartName,
                    PartNumber,
                    StockQuantity,
                    ReorderLevel,
                    UnitPrice,
                    CASE
                        WHEN StockQuantity <= 0 THEN N'OUT OF STOCK'
                        WHEN StockQuantity <= ReorderLevel THEN N'LOW STOCK'
                        ELSE N'In Stock'
                    END AS StockStatus
                FROM dbo.SPARE_PARTS
                WHERE (@Search = N'' OR PartName LIKE @Like OR PartNumber LIKE @Like)
                  AND (@LowOnly = 0 OR StockQuantity <= ReorderLevel)
                ORDER BY
                    CASE WHEN StockQuantity <= 0 THEN 0 WHEN StockQuantity <= ReorderLevel THEN 1 ELSE 2 END,
                    PartName ASC;
                """;

            DataTable dt = DatabaseConnection.ExecuteQuery(sql,
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"),
                DatabaseConnection.Param("@LowOnly", lowOnly ? 1 : 0));

            _grid.DataSource = dt;
            if (_grid.Columns.Contains("PartID"))
            {
                _grid.Columns["PartID"]!.HeaderText = "ID";
                _grid.Columns["PartID"]!.FillWeight = 32;
            }
            if (_grid.Columns.Contains("StockQuantity"))
            {
                _grid.Columns["StockQuantity"]!.HeaderText = "Stock";
                _grid.Columns["StockQuantity"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                _grid.Columns["StockQuantity"]!.FillWeight = 46;
            }
            if (_grid.Columns.Contains("ReorderLevel"))
            {
                _grid.Columns["ReorderLevel"]!.HeaderText = "Reorder";
                _grid.Columns["ReorderLevel"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                _grid.Columns["ReorderLevel"]!.FillWeight = 48;
            }
            if (_grid.Columns.Contains("UnitPrice"))
            {
                _grid.Columns["UnitPrice"]!.HeaderText = "Unit Price (₹)";
                _grid.Columns["UnitPrice"]!.DefaultCellStyle.Format = "N2";
                _grid.Columns["UnitPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                _grid.Columns["UnitPrice"]!.FillWeight = 64;
            }
            if (_grid.Columns.Contains("StockStatus"))
            {
                _grid.Columns["StockStatus"]!.HeaderText = "Alert";
                _grid.Columns["StockStatus"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                _grid.Columns["StockStatus"]!.FillWeight = 70;
            }

            _lblCount.Text = $"{dt.Rows.Count} item(s)";
            UpdateAlertBanner();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load spare parts.\n\n{ex.Message}", "Database Error");
        }
    }

    private void UpdateAlertBanner()
    {
        int outOfStock = Convert.ToInt32(DatabaseConnection.ExecuteScalar(
            "SELECT COUNT(*) FROM dbo.SPARE_PARTS WHERE StockQuantity <= 0;") ?? 0);
        int lowStock = Convert.ToInt32(DatabaseConnection.ExecuteScalar(
            "SELECT COUNT(*) FROM dbo.SPARE_PARTS WHERE StockQuantity > 0 AND StockQuantity <= ReorderLevel;") ?? 0);

        if (outOfStock > 0)
        {
            _lblAlertBanner.BackColor = UiTheme.DangerBg;
            _lblAlertBanner.ForeColor = UiTheme.DangerText;
            _lblAlertBanner.Text = $"⚠ ALERT: {outOfStock} item(s) OUT OF STOCK (red) and {lowStock} item(s) LOW STOCK (orange). Please reorder soon.";
        }
        else if (lowStock > 0)
        {
            _lblAlertBanner.BackColor = UiTheme.WarningBg;
            _lblAlertBanner.ForeColor = UiTheme.WarningText;
            _lblAlertBanner.Text = $"⚠ ALERT: {lowStock} item(s) at or below reorder level (highlighted in orange).";
        }
        else
        {
            _lblAlertBanner.BackColor = UiTheme.SuccessBg;
            _lblAlertBanner.ForeColor = UiTheme.SuccessText;
            _lblAlertBanner.Text = "✓ All spare parts are adequately stocked above reorder levels.";
        }
    }

    /// <summary>
    /// Visually highlights entire rows when StockQuantity <= ReorderLevel:
    /// Red tint for Out of Stock (0), Orange tint for Low Stock (<= ReorderLevel).
    /// </summary>
    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0) return;
        var row = _grid.Rows[e.RowIndex];
        if (row.Cells["StockQuantity"].Value is null or DBNull || row.Cells["ReorderLevel"].Value is null or DBNull)
            return;

        int qty = Convert.ToInt32(row.Cells["StockQuantity"].Value);
        int reorder = Convert.ToInt32(row.Cells["ReorderLevel"].Value);

        if (qty <= 0)
        {
            e.CellStyle!.BackColor = UiTheme.DangerBg;
            e.CellStyle.ForeColor = UiTheme.DangerText;
            e.CellStyle.SelectionBackColor = Color.FromArgb(252, 165, 165);
            e.CellStyle.SelectionForeColor = UiTheme.DangerText;
            if (_grid.Columns[e.ColumnIndex].Name is "StockQuantity" or "StockStatus")
                e.CellStyle.Font = UiTheme.LabelBoldFont;
        }
        else if (qty <= reorder)
        {
            e.CellStyle!.BackColor = UiTheme.WarningBg;
            e.CellStyle.ForeColor = UiTheme.WarningText;
            e.CellStyle.SelectionBackColor = Color.FromArgb(253, 186, 116);
            e.CellStyle.SelectionForeColor = UiTheme.WarningText;
            if (_grid.Columns[e.ColumnIndex].Name is "StockQuantity" or "StockStatus")
                e.CellStyle.Font = UiTheme.LabelBoldFont;
        }
    }

    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(_txtPartName.Text))
        {
            UiTheme.ShowWarning("Part name is required.");
            _txtPartName.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(_txtPartNumber.Text))
        {
            UiTheme.ShowWarning("Part number / SKU is required.");
            _txtPartNumber.Focus();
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
                INSERT INTO dbo.SPARE_PARTS (PartName, PartNumber, StockQuantity, ReorderLevel, UnitPrice)
                VALUES (@Name, @Num, @Stock, @Reorder, @Price);
                """,
                DatabaseConnection.Param("@Name", _txtPartName.Text.Trim()),
                DatabaseConnection.Param("@Num", _txtPartNumber.Text.Trim()),
                DatabaseConnection.Param("@Stock", (int)_numStock.Value),
                DatabaseConnection.Param("@Reorder", (int)_numReorder.Value),
                DatabaseConnection.Param("@Price", _numUnitPrice.Value));

            UiTheme.ShowInfo("Spare part added successfully.");
            ClearFields();
            LoadParts();
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            UiTheme.ShowWarning("A spare part with this part number already exists.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to add spare part.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnUpdate_Click(object? sender, EventArgs e)
    {
        if (_selectedPartId == null)
        {
            UiTheme.ShowWarning("Please select a spare part to update.");
            return;
        }
        if (!ValidateInput()) return;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                """
                UPDATE dbo.SPARE_PARTS
                SET PartName = @Name, PartNumber = @Num, StockQuantity = @Stock, ReorderLevel = @Reorder, UnitPrice = @Price
                WHERE PartID = @PartID;
                """,
                DatabaseConnection.Param("@Name", _txtPartName.Text.Trim()),
                DatabaseConnection.Param("@Num", _txtPartNumber.Text.Trim()),
                DatabaseConnection.Param("@Stock", (int)_numStock.Value),
                DatabaseConnection.Param("@Reorder", (int)_numReorder.Value),
                DatabaseConnection.Param("@Price", _numUnitPrice.Value),
                DatabaseConnection.Param("@PartID", _selectedPartId.Value));

            UiTheme.ShowInfo("Spare part updated successfully.");
            ClearFields();
            LoadParts();
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            UiTheme.ShowWarning("Another spare part with this part number already exists.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update spare part.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnRestock_Click(object? sender, EventArgs e)
    {
        if (_selectedPartId == null)
        {
            UiTheme.ShowWarning("Please select a spare part to restock.");
            return;
        }
        int addQty = (int)_numRestockQty.Value;
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "UPDATE dbo.SPARE_PARTS SET StockQuantity = StockQuantity + @AddQty WHERE PartID = @PartID;",
                DatabaseConnection.Param("@AddQty", addQty),
                DatabaseConnection.Param("@PartID", _selectedPartId.Value));

            UiTheme.ShowInfo($"Added {addQty} unit(s) to '{_txtPartName.Text.Trim()}'.");
            LoadParts();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to restock part.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedPartId == null)
        {
            UiTheme.ShowWarning("Please select a spare part to delete.");
            return;
        }
        if (!UiTheme.Confirm($"Delete spare part '{_txtPartName.Text.Trim()}'?", "Confirm Delete"))
            return;

        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "DELETE FROM dbo.SPARE_PARTS WHERE PartID = @PartID;",
                DatabaseConnection.Param("@PartID", _selectedPartId.Value));

            UiTheme.ShowInfo("Spare part deleted successfully.");
            ClearFields();
            LoadParts();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to delete spare part.\n\n{ex.Message}", "Database Error");
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["PartID"].Value == null)
            return;

        var row = _grid.CurrentRow;
        _selectedPartId = Convert.ToInt32(row.Cells["PartID"].Value);
        _txtPartName.Text = Convert.ToString(row.Cells["PartName"].Value) ?? "";
        _txtPartNumber.Text = Convert.ToString(row.Cells["PartNumber"].Value) ?? "";
        _numStock.Value = Math.Clamp(Convert.ToInt32(row.Cells["StockQuantity"].Value), _numStock.Minimum, _numStock.Maximum);
        _numReorder.Value = Math.Clamp(Convert.ToInt32(row.Cells["ReorderLevel"].Value), _numReorder.Minimum, _numReorder.Maximum);
        _numUnitPrice.Value = Math.Clamp(Convert.ToDecimal(row.Cells["UnitPrice"].Value), _numUnitPrice.Minimum, _numUnitPrice.Maximum);
    }

    private void ClearFields()
    {
        _selectedPartId = null;
        _txtPartName.Clear();
        _txtPartNumber.Clear();
        _numStock.Value = 0;
        _numReorder.Value = 5;
        _numUnitPrice.Value = 0;
        _grid.ClearSelection();
        _txtPartName.Focus();
    }
}

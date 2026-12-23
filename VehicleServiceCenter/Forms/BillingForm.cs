using System.Data;
using System.Drawing.Printing;
using Microsoft.Data.SqlClient;
using VehicleServiceCenter.Database;

namespace VehicleServiceCenter.Forms;

public class BillingForm : Form
{
    private sealed class BookingOption
    {
        public int BookingID { get; init; }
        public string CustomerName { get; init; } = "";
        public string CustomerPhone { get; init; } = "";
        public string VehicleInfo { get; init; } = "";
        public string ServiceName { get; init; } = "";
        public string MechanicName { get; init; } = "";
        public decimal BasePrice { get; init; }
        public override string ToString() => $"JC-{BookingID:D4} | {CustomerName} — {VehicleInfo} ({ServiceName})";
    }

    private sealed class PartOption
    {
        public int PartID { get; init; }
        public string PartName { get; init; } = "";
        public string PartNumber { get; init; } = "";
        public int StockQuantity { get; init; }
        public decimal UnitPrice { get; init; }
        public override string ToString() => $"{PartName} [{PartNumber}] — {UiTheme.FormatCurrency(UnitPrice)} (Stock: {StockQuantity})";
    }

    private sealed class BillLineItem
    {
        public int PartID { get; init; }
        public string PartName { get; init; } = "";
        public string PartNumber { get; init; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; init; }
        public decimal LineTotal => Quantity * UnitPrice;
    }

    private sealed class PrintableInvoiceData
    {
        public int BillID { get; init; }
        public int BookingID { get; init; }
        public DateTime BillDate { get; init; }
        public string CustomerName { get; init; } = "";
        public string CustomerPhone { get; init; } = "";
        public string VehicleInfo { get; init; } = "";
        public string ServiceName { get; init; } = "";
        public string MechanicName { get; init; } = "";
        public decimal ServiceCharge { get; init; }
        public decimal PartsCharge { get; init; }
        public decimal TaxRate { get; init; }
        public decimal TaxAmount { get; init; }
        public decimal TotalAmount { get; init; }
        public string PaymentStatus { get; init; } = "Paid";
        public string PaymentMethod { get; init; } = "Cash";
        public List<BillLineItem> LineItems { get; init; } = [];
    }

    private readonly int? _preselectedBookingId;
    private readonly List<BillLineItem> _cartItems = [];
    private PrintableInvoiceData? _invoiceToPrint;

    // Tab 1 controls
    private readonly ComboBox _cmbBooking;
    private readonly Label _lblCustomerInfo;
    private readonly Label _lblVehicleInfo;
    private readonly NumericUpDown _numServiceCharge;
    private readonly ComboBox _cmbPart;
    private readonly NumericUpDown _numPartQty;
    private readonly DataGridView _cartGrid;
    private readonly NumericUpDown _numTaxRate;
    private readonly ComboBox _cmbPaymentMethod;
    private readonly ComboBox _cmbPaymentStatus;
    private readonly Label _lblLaborTotal;
    private readonly Label _lblPartsTotal;
    private readonly Label _lblSubtotal;
    private readonly Label _lblTaxTotal;
    private readonly Label _lblGrandTotal;
    private readonly Button _btnSaveBill;
    private readonly Button _btnPrintCurrent;

    // Tab 2 controls
    private readonly TextBox _txtSearchBills;
    private readonly DataGridView _billsGrid;
    private readonly Button _btnMarkPaid;
    private readonly Button _btnPrintSaved;

    public BillingForm(int? preselectedBookingId = null)
    {
        _preselectedBookingId = preselectedBookingId;

        Text = "Billing & Invoices";
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.LabelFont;

        var header = new Panel();
        UiTheme.ConfigureModuleHeader(header, "Billing & Invoices", "Generate itemized invoices, deduct spare parts stock automatically, and print receipts.");

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
            Padding = new Point(16, 6)
        };

        var tabCreate = new TabPage("Create New Invoice") { BackColor = UiTheme.CanvasBg, Padding = new Padding(14) };
        var tabSaved = new TabPage("Saved Invoices") { BackColor = UiTheme.CanvasBg, Padding = new Padding(14) };

        // ==================== TAB 1: CREATE INVOICE ====================
        var rightSummary = UiTheme.CreateCard(new Padding(18));
        rightSummary.Dock = DockStyle.Right;
        rightSummary.Width = 320;

        var sumTitle = new Label
        {
            Text = "Invoice Summary",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, 16),
            AutoSize = true
        };

        int sy = 56;
        var lblTax = UiTheme.CreateFieldLabel("Tax Rate (GST %)");
        lblTax.Location = new Point(18, sy);
        _numTaxRate = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Location = new Point(180, sy - 2),
            Width = 118,
            DecimalPlaces = 2,
            Minimum = 0,
            Maximum = 50,
            Value = 18.00m
        };
        _numTaxRate.ValueChanged += (_, _) => RecalculateTotals();

        sy += 40;
        var lblMethod = UiTheme.CreateFieldLabel("Payment Method");
        lblMethod.Location = new Point(18, sy);
        _cmbPaymentMethod = UiTheme.CreateComboBox();
        _cmbPaymentMethod.Location = new Point(18, sy + 22);
        _cmbPaymentMethod.Width = 136;
        _cmbPaymentMethod.Items.AddRange(["Cash", "Card", "UPI", "Bank Transfer"]);
        _cmbPaymentMethod.SelectedIndex = 0;

        var lblPayStatus = UiTheme.CreateFieldLabel("Status");
        lblPayStatus.Location = new Point(166, sy);
        _cmbPaymentStatus = UiTheme.CreateComboBox();
        _cmbPaymentStatus.Location = new Point(166, sy + 22);
        _cmbPaymentStatus.Width = 132;
        _cmbPaymentStatus.Items.AddRange(["Paid", "Pending"]);
        _cmbPaymentStatus.SelectedIndex = 0;

        sy += 68;
        var divider1 = new Panel { Location = new Point(18, sy), Size = new Size(280, 1), BackColor = UiTheme.BorderColor };

        sy += 16;
        _lblLaborTotal = AddSummaryRow(rightSummary, "Service / Labor:", "₹0.00", sy);
        sy += 30;
        _lblPartsTotal = AddSummaryRow(rightSummary, "Spare Parts:", "₹0.00", sy);
        sy += 30;
        _lblSubtotal = AddSummaryRow(rightSummary, "Subtotal:", "₹0.00", sy, bold: true);
        sy += 30;
        _lblTaxTotal = AddSummaryRow(rightSummary, "Tax (18%):", "₹0.00", sy);

        sy += 38;
        var divider2 = new Panel { Location = new Point(18, sy), Size = new Size(280, 2), BackColor = UiTheme.SidebarBg };
        sy += 14;

        var lblTotalTitle = new Label
        {
            Text = "GRAND TOTAL",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(18, sy + 4),
            AutoSize = true
        };
        _lblGrandTotal = new Label
        {
            Text = "₹0.00",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = UiTheme.Primary,
            TextAlign = ContentAlignment.MiddleRight,
            Location = new Point(130, sy - 2),
            Size = new Size(168, 32)
        };

        sy += 56;
        _btnSaveBill = UiTheme.CreateButton("Save Invoice & Deduct Stock", UiTheme.Success, width: 280, height: 42);
        _btnSaveBill.Location = new Point(18, sy);
        _btnSaveBill.Click += BtnSaveBill_Click;

        sy += 52;
        _btnPrintCurrent = UiTheme.CreateButton("Print Preview Invoice", UiTheme.Primary, width: 280, height: 38);
        _btnPrintCurrent.Location = new Point(18, sy);
        _btnPrintCurrent.Click += BtnPrintCurrent_Click;

        var btnReset = UiTheme.CreateButton("Clear Invoice Form", UiTheme.Secondary, width: 280, height: 34);
        btnReset.Location = new Point(18, sy + 48);
        btnReset.Click += (_, _) => ResetInvoiceForm();

        rightSummary.Controls.AddRange([
            sumTitle, lblTax, _numTaxRate, lblMethod, _cmbPaymentMethod,
            lblPayStatus, _cmbPaymentStatus, divider1, divider2,
            lblTotalTitle, _lblGrandTotal, _btnSaveBill, _btnPrintCurrent, btnReset
        ]);

        var spacer = new Panel { Dock = DockStyle.Right, Width = 14 };

        var leftPanel = new Panel { Dock = DockStyle.Fill };

        // Top booking selection card
        var bookingCard = UiTheme.CreateCard(new Padding(16));
        bookingCard.Dock = DockStyle.Top;
        bookingCard.Height = 160;

        var bkTitle = new Label
        {
            Text = "1. Select Completed Booking",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(16, 12),
            AutoSize = true
        };

        _cmbBooking = UiTheme.CreateComboBox();
        _cmbBooking.Location = new Point(16, 42);
        _cmbBooking.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _cmbBooking.Width = bookingCard.Width - 130;
        _cmbBooking.SelectedIndexChanged += CmbBooking_SelectedIndexChanged;

        var btnReloadBookings = UiTheme.CreateButton("↻ Reload", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 92, height: 28);
        btnReloadBookings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnReloadBookings.Location = new Point(bookingCard.Width - 108, 40);
        btnReloadBookings.Click += (_, _) =>
        {
            LoadCompletedBookings();
            LoadSpareParts();
        };

        _lblCustomerInfo = new Label
        {
            Text = "Customer: —",
            Font = UiTheme.LabelFont,
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(16, 78),
            AutoSize = true
        };
        _lblVehicleInfo = new Label
        {
            Text = "Vehicle: —",
            Font = UiTheme.LabelFont,
            ForeColor = UiTheme.TextMuted,
            Location = new Point(16, 100),
            AutoSize = true
        };

        var lblLaborEdit = UiTheme.CreateFieldLabel("Service / Labor Charge (₹):");
        lblLaborEdit.Location = new Point(16, 126);
        _numServiceCharge = new NumericUpDown
        {
            Font = UiTheme.LabelBoldFont,
            Location = new Point(208, 123),
            Width = 140,
            DecimalPlaces = 2,
            Minimum = 0,
            Maximum = 500000,
            ThousandsSeparator = true
        };
        _numServiceCharge.ValueChanged += (_, _) => RecalculateTotals();

        bookingCard.Controls.AddRange([
            bkTitle, _cmbBooking, btnReloadBookings, _lblCustomerInfo, _lblVehicleInfo,
            lblLaborEdit, _numServiceCharge
        ]);

        var vSpacer = new Panel { Dock = DockStyle.Top, Height = 12 };

        // Spare parts card
        var partsCard = UiTheme.CreateCard(new Padding(16));
        partsCard.Dock = DockStyle.Fill;

        var partsTitle = new Label
        {
            Text = "2. Add Spare Parts Used (Auto-deducted from inventory on save)",
            Font = UiTheme.SectionTitleFont,
            ForeColor = UiTheme.TextPrimary,
            Dock = DockStyle.Top,
            Height = 28
        };

        var partBar = new Panel { Dock = DockStyle.Top, Height = 44 };
        _cmbPart = UiTheme.CreateComboBox();
        _cmbPart.Location = new Point(0, 8);
        _cmbPart.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _cmbPart.Width = partBar.Width - 280;

        var lblQty = new Label
        {
            Text = "Qty:",
            Font = UiTheme.LabelBoldFont,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(partBar.Width - 270, 11),
            AutoSize = true
        };
        _numPartQty = new NumericUpDown
        {
            Font = UiTheme.LabelFont,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(partBar.Width - 234, 8),
            Width = 66,
            Minimum = 1,
            Maximum = 500,
            Value = 1
        };
        var btnAddPart = UiTheme.CreateButton("+ Add Part", UiTheme.Primary, width: 100, height: 30);
        btnAddPart.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAddPart.Location = new Point(partBar.Width - 158, 6);
        btnAddPart.Click += BtnAddPart_Click;

        var btnRemovePart = UiTheme.CreateButton("Remove", UiTheme.Danger, width: 82, height: 30);
        btnRemovePart.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRemovePart.Location = new Point(partBar.Width - 50, 6);
        btnRemovePart.Click += BtnRemovePart_Click;

        partBar.Resize += (_, _) =>
        {
            btnRemovePart.Left = partBar.ClientSize.Width - btnRemovePart.Width;
            btnAddPart.Left = btnRemovePart.Left - btnAddPart.Width - 8;
            _numPartQty.Left = btnAddPart.Left - _numPartQty.Width - 8;
            lblQty.Left = _numPartQty.Left - lblQty.Width - 4;
            _cmbPart.Width = Math.Max(140, lblQty.Left - 12);
        };
        partBar.Controls.AddRange([_cmbPart, lblQty, _numPartQty, btnAddPart, btnRemovePart]);

        _cartGrid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_cartGrid);

        partsCard.Controls.Add(_cartGrid);
        partsCard.Controls.Add(partBar);
        partsCard.Controls.Add(partsTitle);

        leftPanel.Controls.Add(partsCard);
        leftPanel.Controls.Add(vSpacer);
        leftPanel.Controls.Add(bookingCard);

        tabCreate.Controls.Add(leftPanel);
        tabCreate.Controls.Add(spacer);
        tabCreate.Controls.Add(rightSummary);

        // ==================== TAB 2: SAVED INVOICES ====================
        var savedCard = UiTheme.CreateCard(new Padding(16));
        savedCard.Dock = DockStyle.Fill;

        var savedToolbar = new Panel { Dock = DockStyle.Top, Height = 46 };
        var lblSearchBills = new Label
        {
            Text = "Search:",
            Font = UiTheme.LabelBoldFont,
            Location = new Point(0, 10),
            AutoSize = true
        };
        _txtSearchBills = UiTheme.CreateTextBox();
        _txtSearchBills.Location = new Point(60, 7);
        _txtSearchBills.Width = 260;
        _txtSearchBills.PlaceholderText = "Customer, plate, or invoice #...";
        _txtSearchBills.TextChanged += (_, _) => LoadSavedBills();

        var btnRefreshBills = UiTheme.CreateButton("Refresh", UiTheme.CanvasBg, UiTheme.TextPrimary, width: 88, height: 30);
        btnRefreshBills.Location = new Point(332, 6);
        btnRefreshBills.Click += (_, _) => LoadSavedBills();

        _btnMarkPaid = UiTheme.CreateButton("Mark as Paid", UiTheme.Success, width: 120, height: 30);
        _btnMarkPaid.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnMarkPaid.Location = new Point(savedToolbar.Width - 280, 6);
        _btnMarkPaid.Click += BtnMarkPaid_Click;

        _btnPrintSaved = UiTheme.CreateButton("Print Preview", UiTheme.Primary, width: 126, height: 30);
        _btnPrintSaved.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnPrintSaved.Location = new Point(savedToolbar.Width - 146, 6);
        _btnPrintSaved.Click += BtnPrintSaved_Click;

        savedToolbar.Resize += (_, _) =>
        {
            _btnPrintSaved.Left = savedToolbar.ClientSize.Width - _btnPrintSaved.Width;
            _btnMarkPaid.Left = _btnPrintSaved.Left - _btnMarkPaid.Width - 8;
        };
        savedToolbar.Controls.AddRange([lblSearchBills, _txtSearchBills, btnRefreshBills, _btnMarkPaid, _btnPrintSaved]);

        _billsGrid = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.StyleDataGridView(_billsGrid);
        _billsGrid.CellFormatting += BillsGrid_CellFormatting;

        savedCard.Controls.Add(_billsGrid);
        savedCard.Controls.Add(savedToolbar);
        tabSaved.Controls.Add(savedCard);

        tabs.TabPages.Add(tabCreate);
        tabs.TabPages.Add(tabSaved);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
        body.Controls.Add(tabs);

        Controls.Add(body);
        Controls.Add(header);

        Load += (_, _) =>
        {
            LoadCompletedBookings();
            LoadSpareParts();
            RefreshCartGrid();
            LoadSavedBills();
        };
    }

    private static Label AddSummaryRow(Panel container, string caption, string initialValue, int top, bool bold = false)
    {
        var lblCap = new Label
        {
            Text = caption,
            Font = bold ? UiTheme.LabelBoldFont : UiTheme.LabelFont,
            ForeColor = bold ? UiTheme.TextPrimary : UiTheme.TextMuted,
            Location = new Point(18, top),
            AutoSize = true
        };
        var lblVal = new Label
        {
            Text = initialValue,
            Font = bold ? UiTheme.LabelBoldFont : UiTheme.LabelFont,
            ForeColor = UiTheme.TextPrimary,
            TextAlign = ContentAlignment.MiddleRight,
            Location = new Point(160, top),
            Size = new Size(138, 22)
        };
        container.Controls.Add(lblCap);
        container.Controls.Add(lblVal);
        return lblVal;
    }

    private void LoadCompletedBookings()
    {
        try
        {
            _cmbBooking.Items.Clear();
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT
                    b.BookingID,
                    c.FullName AS CustomerName,
                    c.Phone AS CustomerPhone,
                    v.LicensePlate + ' ' + v.Make + ' ' + v.Model AS VehicleInfo,
                    s.ServiceName,
                    s.BasePrice,
                    ISNULL(m.FullName, N'Unassigned') AS MechanicName
                FROM dbo.BOOKING b
                INNER JOIN dbo.CUSTOMER c ON b.CustomerID = c.CustomerID
                INNER JOIN dbo.VEHICLE  v ON b.VehicleID  = v.VehicleID
                INNER JOIN dbo.SERVICE  s ON b.ServiceID  = s.ServiceID
                LEFT  JOIN dbo.MECHANIC m ON b.MechanicID = m.MechanicID
                LEFT  JOIN dbo.BILL    bl ON b.BookingID  = bl.BookingID
                WHERE b.Status = N'Completed' AND bl.BillID IS NULL
                ORDER BY b.BookingID DESC;
                """);

            int selectIdx = 0;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DataRow r = dt.Rows[i];
                int bid = Convert.ToInt32(r["BookingID"]);
                _cmbBooking.Items.Add(new BookingOption
                {
                    BookingID = bid,
                    CustomerName = Convert.ToString(r["CustomerName"]) ?? "",
                    CustomerPhone = Convert.ToString(r["CustomerPhone"]) ?? "",
                    VehicleInfo = Convert.ToString(r["VehicleInfo"]) ?? "",
                    ServiceName = Convert.ToString(r["ServiceName"]) ?? "",
                    MechanicName = Convert.ToString(r["MechanicName"]) ?? "",
                    BasePrice = Convert.ToDecimal(r["BasePrice"])
                });
                if (_preselectedBookingId.HasValue && bid == _preselectedBookingId.Value)
                    selectIdx = i;
            }

            if (_cmbBooking.Items.Count > 0)
                _cmbBooking.SelectedIndex = selectIdx;
            else
            {
                _lblCustomerInfo.Text = "Customer: No completed unbilled bookings available.";
                _lblVehicleInfo.Text = "Vehicle: Complete a job card in Bookings first.";
                _numServiceCharge.Value = 0;
            }
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load completed bookings.\n\n{ex.Message}", "Database Error");
        }
    }

    private void LoadSpareParts()
    {
        try
        {
            _cmbPart.Items.Clear();
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT PartID, PartName, PartNumber, StockQuantity, UnitPrice
                FROM dbo.SPARE_PARTS
                WHERE StockQuantity > 0
                ORDER BY PartName ASC;
                """);

            foreach (DataRow r in dt.Rows)
            {
                _cmbPart.Items.Add(new PartOption
                {
                    PartID = Convert.ToInt32(r["PartID"]),
                    PartName = Convert.ToString(r["PartName"]) ?? "",
                    PartNumber = Convert.ToString(r["PartNumber"]) ?? "",
                    StockQuantity = Convert.ToInt32(r["StockQuantity"]),
                    UnitPrice = Convert.ToDecimal(r["UnitPrice"])
                });
            }
            if (_cmbPart.Items.Count > 0) _cmbPart.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load spare parts.\n\n{ex.Message}", "Database Error");
        }
    }

    private void CmbBooking_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_cmbBooking.SelectedItem is not BookingOption b) return;
        _lblCustomerInfo.Text = $"Customer: {b.CustomerName}  ({b.CustomerPhone})   |   Mechanic: {b.MechanicName}";
        _lblVehicleInfo.Text = $"Vehicle: {b.VehicleInfo}   |   Service: {b.ServiceName}";
        _numServiceCharge.Value = Math.Clamp(b.BasePrice, _numServiceCharge.Minimum, _numServiceCharge.Maximum);
        RecalculateTotals();
    }

    private void BtnAddPart_Click(object? sender, EventArgs e)
    {
        if (_cmbPart.SelectedItem is not PartOption part)
        {
            UiTheme.ShowWarning("No in-stock spare part selected.");
            return;
        }

        int addQty = (int)_numPartQty.Value;
        var existing = _cartItems.FirstOrDefault(x => x.PartID == part.PartID);
        int alreadyAdded = existing?.Quantity ?? 0;

        if (alreadyAdded + addQty > part.StockQuantity)
        {
            UiTheme.ShowWarning(
                $"Insufficient stock for '{part.PartName}'. Available: {part.StockQuantity}, already in bill: {alreadyAdded}.");
            return;
        }

        if (existing != null)
            existing.Quantity += addQty;
        else
            _cartItems.Add(new BillLineItem
            {
                PartID = part.PartID,
                PartName = part.PartName,
                PartNumber = part.PartNumber,
                Quantity = addQty,
                UnitPrice = part.UnitPrice
            });

        _numPartQty.Value = 1;
        RefreshCartGrid();
    }

    private void BtnRemovePart_Click(object? sender, EventArgs e)
    {
        if (_cartGrid.CurrentRow == null || _cartGrid.CurrentRow.Index < 0 || _cartGrid.CurrentRow.Index >= _cartItems.Count)
            return;

        _cartItems.RemoveAt(_cartGrid.CurrentRow.Index);
        RefreshCartGrid();
    }

    private void RefreshCartGrid()
    {
        var table = new DataTable();
        table.Columns.Add("PartName", typeof(string));
        table.Columns.Add("PartNumber", typeof(string));
        table.Columns.Add("Quantity", typeof(int));
        table.Columns.Add("UnitPrice", typeof(decimal));
        table.Columns.Add("LineTotal", typeof(decimal));

        foreach (var item in _cartItems)
            table.Rows.Add(item.PartName, item.PartNumber, item.Quantity, item.UnitPrice, item.LineTotal);

        _cartGrid.DataSource = table;
        if (_cartGrid.Columns.Contains("PartName")) _cartGrid.Columns["PartName"]!.HeaderText = "Spare Part";
        if (_cartGrid.Columns.Contains("PartNumber")) _cartGrid.Columns["PartNumber"]!.HeaderText = "Part #";
        if (_cartGrid.Columns.Contains("Quantity"))
        {
            _cartGrid.Columns["Quantity"]!.HeaderText = "Qty";
            _cartGrid.Columns["Quantity"]!.FillWeight = 40;
            _cartGrid.Columns["Quantity"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
        if (_cartGrid.Columns.Contains("UnitPrice"))
        {
            _cartGrid.Columns["UnitPrice"]!.HeaderText = "Unit Price (₹)";
            _cartGrid.Columns["UnitPrice"]!.FillWeight = 70;
            _cartGrid.Columns["UnitPrice"]!.DefaultCellStyle.Format = "N2";
            _cartGrid.Columns["UnitPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        if (_cartGrid.Columns.Contains("LineTotal"))
        {
            _cartGrid.Columns["LineTotal"]!.HeaderText = "Total (₹)";
            _cartGrid.Columns["LineTotal"]!.FillWeight = 75;
            _cartGrid.Columns["LineTotal"]!.DefaultCellStyle.Format = "N2";
            _cartGrid.Columns["LineTotal"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        RecalculateTotals();
    }

    private (decimal Labor, decimal Parts, decimal Subtotal, decimal Tax, decimal Total) RecalculateTotals()
    {
        decimal labor = _numServiceCharge.Value;
        decimal parts = _cartItems.Sum(x => x.LineTotal);
        decimal subtotal = labor + parts;
        decimal taxRate = _numTaxRate.Value;
        decimal tax = Math.Round(subtotal * (taxRate / 100m), 2);
        decimal total = subtotal + tax;

        _lblLaborTotal.Text = UiTheme.FormatCurrency(labor);
        _lblPartsTotal.Text = UiTheme.FormatCurrency(parts);
        _lblSubtotal.Text = UiTheme.FormatCurrency(subtotal);
        _lblTaxTotal.Text = UiTheme.FormatCurrency(tax);
        _lblGrandTotal.Text = UiTheme.FormatCurrency(total);

        // Update tax caption label if present
        foreach (Control c in _lblTaxTotal.Parent!.Controls)
        {
            if (c is Label lbl && lbl.Text.StartsWith("Tax ("))
                lbl.Text = $"Tax ({taxRate:0.##}%):";
        }

        return (labor, parts, subtotal, tax, total);
    }

    /// <summary>
    /// Saves the invoice and deducts used spare parts stock atomically inside a SQL transaction.
    /// </summary>
    private void BtnSaveBill_Click(object? sender, EventArgs e)
    {
        if (_cmbBooking.SelectedItem is not BookingOption booking)
        {
            UiTheme.ShowWarning("Please select a completed booking to bill.");
            return;
        }

        var (labor, parts, _, tax, total) = RecalculateTotals();
        string payStatus = _cmbPaymentStatus.SelectedItem?.ToString() ?? "Paid";
        string payMethod = _cmbPaymentMethod.SelectedItem?.ToString() ?? "Cash";

        try
        {
            int newBillId;
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using var tx = conn.BeginTransaction();
                try
                {
                    // 1. Deduct stock safely for each spare part line item
                    foreach (var item in _cartItems)
                    {
                        using var deductCmd = new SqlCommand(
                            """
                            UPDATE dbo.SPARE_PARTS
                            SET StockQuantity = StockQuantity - @Qty
                            WHERE PartID = @PartID AND StockQuantity >= @Qty;
                            """, conn, tx);
                        deductCmd.Parameters.Add(DatabaseConnection.Param("@Qty", item.Quantity));
                        deductCmd.Parameters.Add(DatabaseConnection.Param("@PartID", item.PartID));

                        int updated = deductCmd.ExecuteNonQuery();
                        if (updated == 0)
                            throw new InvalidOperationException($"Insufficient stock for '{item.PartName}'. Transaction rolled back.");
                    }

                    // 2. Insert BILL record and capture generated BillID
                    using var insertCmd = new SqlCommand(
                        """
                        INSERT INTO dbo.BILL (BookingID, BillDate, ServiceCharge, PartsCharge, TaxAmount, TotalAmount, PaymentStatus, PaymentMethod)
                        OUTPUT INSERTED.BillID
                        VALUES (@BookingID, GETDATE(), @ServiceCharge, @PartsCharge, @TaxAmount, @TotalAmount, @PaymentStatus, @PaymentMethod);
                        """, conn, tx);
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@BookingID", booking.BookingID));
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@ServiceCharge", labor));
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@PartsCharge", parts));
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@TaxAmount", tax));
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@TotalAmount", total));
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@PaymentStatus", payStatus));
                    insertCmd.Parameters.Add(DatabaseConnection.Param("@PaymentMethod", payMethod));

                    newBillId = Convert.ToInt32(insertCmd.ExecuteScalar());
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }

            // Prepare printable invoice snapshot with itemized parts
            _invoiceToPrint = new PrintableInvoiceData
            {
                BillID = newBillId,
                BookingID = booking.BookingID,
                BillDate = DateTime.Now,
                CustomerName = booking.CustomerName,
                CustomerPhone = booking.CustomerPhone,
                VehicleInfo = booking.VehicleInfo,
                ServiceName = booking.ServiceName,
                MechanicName = booking.MechanicName,
                ServiceCharge = labor,
                PartsCharge = parts,
                TaxRate = _numTaxRate.Value,
                TaxAmount = tax,
                TotalAmount = total,
                PaymentStatus = payStatus,
                PaymentMethod = payMethod,
                LineItems = _cartItems.Select(x => new BillLineItem
                {
                    PartID = x.PartID,
                    PartName = x.PartName,
                    PartNumber = x.PartNumber,
                    Quantity = x.Quantity,
                    UnitPrice = x.UnitPrice
                }).ToList()
            };

            UiTheme.ShowInfo($"Invoice #INV-{newBillId:D4} saved successfully and spare parts stock updated!");

            if (UiTheme.Confirm("Would you like to open the printable invoice preview now?", "Print Invoice"))
                ShowPrintPreview(_invoiceToPrint);

            _cartItems.Clear();
            RefreshCartGrid();
            LoadCompletedBookings();
            LoadSpareParts();
            LoadSavedBills();
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            UiTheme.ShowWarning("An invoice has already been generated for this booking.");
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to save invoice.\n\n{ex.Message}", "Billing Error");
        }
    }

    private void BtnPrintCurrent_Click(object? sender, EventArgs e)
    {
        if (_cmbBooking.SelectedItem is BookingOption booking)
        {
            var (labor, parts, _, tax, total) = RecalculateTotals();
            _invoiceToPrint = new PrintableInvoiceData
            {
                BillID = 0,
                BookingID = booking.BookingID,
                BillDate = DateTime.Now,
                CustomerName = booking.CustomerName,
                CustomerPhone = booking.CustomerPhone,
                VehicleInfo = booking.VehicleInfo,
                ServiceName = booking.ServiceName,
                MechanicName = booking.MechanicName,
                ServiceCharge = labor,
                PartsCharge = parts,
                TaxRate = _numTaxRate.Value,
                TaxAmount = tax,
                TotalAmount = total,
                PaymentStatus = _cmbPaymentStatus.SelectedItem?.ToString() ?? "Pending",
                PaymentMethod = _cmbPaymentMethod.SelectedItem?.ToString() ?? "Cash",
                LineItems = _cartItems.ToList()
            };
            ShowPrintPreview(_invoiceToPrint);
        }
        else if (_invoiceToPrint != null)
        {
            ShowPrintPreview(_invoiceToPrint);
        }
        else
        {
            UiTheme.ShowWarning("Please select a completed booking first.");
        }
    }

    private void LoadSavedBills()
    {
        try
        {
            string search = _txtSearchBills.Text.Trim();
            DataTable dt = DatabaseConnection.ExecuteQuery(
                """
                SELECT
                    bl.BillID,
                    'INV-' + RIGHT('0000' + CAST(bl.BillID AS VARCHAR(10)), 4) AS InvoiceNo,
                    b.BookingID,
                    c.FullName AS Customer,
                    c.Phone AS CustomerPhone,
                    v.LicensePlate + ' ' + v.Make + ' ' + v.Model AS Vehicle,
                    s.ServiceName AS Service,
                    ISNULL(m.FullName, N'Unassigned') AS Mechanic,
                    bl.BillDate,
                    bl.ServiceCharge,
                    bl.PartsCharge,
                    bl.TaxAmount,
                    bl.TotalAmount,
                    bl.PaymentStatus,
                    bl.PaymentMethod
                FROM dbo.BILL bl
                INNER JOIN dbo.BOOKING  b ON bl.BookingID = b.BookingID
                INNER JOIN dbo.CUSTOMER c ON b.CustomerID = c.CustomerID
                INNER JOIN dbo.VEHICLE  v ON b.VehicleID  = v.VehicleID
                INNER JOIN dbo.SERVICE  s ON b.ServiceID  = s.ServiceID
                LEFT  JOIN dbo.MECHANIC m ON b.MechanicID = m.MechanicID
                WHERE (@Search = N''
                    OR c.FullName LIKE @Like
                    OR v.LicensePlate LIKE @Like
                    OR CAST(bl.BillID AS VARCHAR(20)) LIKE @Like)
                ORDER BY bl.BillID DESC;
                """,
                DatabaseConnection.Param("@Search", search),
                DatabaseConnection.Param("@Like", $"%{search}%"));

            _billsGrid.DataSource = dt;
            foreach (string col in new[] { "BillID", "BookingID", "CustomerPhone", "Mechanic" })
            {
                if (_billsGrid.Columns.Contains(col))
                    _billsGrid.Columns[col]!.Visible = false;
            }
            if (_billsGrid.Columns.Contains("BillDate"))
                _billsGrid.Columns["BillDate"]!.DefaultCellStyle.Format = "dd MMM yyyy";
            foreach (string moneyCol in new[] { "ServiceCharge", "PartsCharge", "TaxAmount", "TotalAmount" })
            {
                if (_billsGrid.Columns.Contains(moneyCol))
                {
                    _billsGrid.Columns[moneyCol]!.DefaultCellStyle.Format = "N2";
                    _billsGrid.Columns[moneyCol]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Unable to load saved invoices.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BillsGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _billsGrid.Columns[e.ColumnIndex].Name != "PaymentStatus") return;
        string st = Convert.ToString(e.Value) ?? "";
        if (st == "Paid")
        {
            e.CellStyle!.BackColor = UiTheme.SuccessBg;
            e.CellStyle.ForeColor = UiTheme.SuccessText;
        }
        else
        {
            e.CellStyle!.BackColor = UiTheme.WarningBg;
            e.CellStyle.ForeColor = UiTheme.WarningText;
        }
        e.CellStyle.Font = UiTheme.LabelBoldFont;
    }

    private void BtnMarkPaid_Click(object? sender, EventArgs e)
    {
        if (_billsGrid.CurrentRow == null || _billsGrid.CurrentRow.Cells["BillID"].Value == null)
        {
            UiTheme.ShowWarning("Please select an invoice.");
            return;
        }
        int billId = Convert.ToInt32(_billsGrid.CurrentRow.Cells["BillID"].Value);
        try
        {
            DatabaseConnection.ExecuteNonQuery(
                "UPDATE dbo.BILL SET PaymentStatus = N'Paid' WHERE BillID = @BillID;",
                DatabaseConnection.Param("@BillID", billId));
            UiTheme.ShowInfo($"Invoice INV-{billId:D4} marked as Paid.");
            LoadSavedBills();
        }
        catch (Exception ex)
        {
            UiTheme.ShowError($"Failed to update payment status.\n\n{ex.Message}", "Database Error");
        }
    }

    private void BtnPrintSaved_Click(object? sender, EventArgs e)
    {
        if (_billsGrid.CurrentRow == null || _billsGrid.CurrentRow.Cells["BillID"].Value == null)
        {
            UiTheme.ShowWarning("Please select an invoice to preview.");
            return;
        }
        var r = _billsGrid.CurrentRow;
        decimal svc = Convert.ToDecimal(r.Cells["ServiceCharge"].Value);
        decimal parts = Convert.ToDecimal(r.Cells["PartsCharge"].Value);
        decimal tax = Convert.ToDecimal(r.Cells["TaxAmount"].Value);
        decimal sub = svc + parts;
        decimal rate = sub > 0 ? Math.Round(tax / sub * 100m, 2) : 0m;

        var data = new PrintableInvoiceData
        {
            BillID = Convert.ToInt32(r.Cells["BillID"].Value),
            BookingID = Convert.ToInt32(r.Cells["BookingID"].Value),
            BillDate = Convert.ToDateTime(r.Cells["BillDate"].Value),
            CustomerName = Convert.ToString(r.Cells["Customer"].Value) ?? "",
            CustomerPhone = Convert.ToString(r.Cells["CustomerPhone"].Value) ?? "",
            VehicleInfo = Convert.ToString(r.Cells["Vehicle"].Value) ?? "",
            ServiceName = Convert.ToString(r.Cells["Service"].Value) ?? "",
            MechanicName = Convert.ToString(r.Cells["Mechanic"].Value) ?? "",
            ServiceCharge = svc,
            PartsCharge = parts,
            TaxRate = rate,
            TaxAmount = tax,
            TotalAmount = Convert.ToDecimal(r.Cells["TotalAmount"].Value),
            PaymentStatus = Convert.ToString(r.Cells["PaymentStatus"].Value) ?? "Paid",
            PaymentMethod = Convert.ToString(r.Cells["PaymentMethod"].Value) ?? "Cash"
        };
        ShowPrintPreview(data);
    }

    private void ShowPrintPreview(PrintableInvoiceData invoice)
    {
        _invoiceToPrint = invoice;
        using var doc = new PrintDocument();
        doc.DocumentName = invoice.BillID > 0 ? $"Invoice_INV-{invoice.BillID:D4}" : "Invoice_Draft";
        doc.PrintPage += PrintInvoicePage;

        using var preview = new PrintPreviewDialog
        {
            Document = doc,
            Width = 920,
            Height = 720,
            StartPosition = FormStartPosition.CenterParent
        };
        preview.ShowDialog(this);
    }

    private void PrintInvoicePage(object? sender, PrintPageEventArgs e)
    {
        if (_invoiceToPrint == null || e.Graphics == null) return;
        var g = e.Graphics;
        var inv = _invoiceToPrint;

        int left = e.MarginBounds.Left;
        int right = e.MarginBounds.Right;
        int width = right - left;
        int y = e.MarginBounds.Top;

        using var titleFont = new Font("Segoe UI", 20f, FontStyle.Bold);
        using var subFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        using var headFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        using var bodyFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        using var totalFont = new Font("Segoe UI", 13f, FontStyle.Bold);
        using var darkBrush = new SolidBrush(UiTheme.SidebarBg);
        using var primaryBrush = new SolidBrush(UiTheme.Primary);
        using var mutedBrush = new SolidBrush(UiTheme.TextMuted);
        using var linePen = new Pen(UiTheme.BorderColor, 1);

        // Header banner
        g.FillRectangle(darkBrush, left, y, width, 86);
        g.DrawString("AutoCare Pro", titleFont, Brushes.White, left + 20, y + 14);
        g.DrawString("Vehicle Service Center & Garage Management", subFont, Brushes.LightGray, left + 22, y + 52);

        string invLabel = inv.BillID > 0 ? $"INVOICE #INV-{inv.BillID:D4}" : "DRAFT INVOICE";
        var invSz = g.MeasureString(invLabel, headFont);
        g.DrawString(invLabel, headFont, Brushes.White, right - invSz.Width - 20, y + 20);
        string dateTxt = $"Date: {inv.BillDate:dd MMM yyyy}";
        var dtSz = g.MeasureString(dateTxt, subFont);
        g.DrawString(dateTxt, subFont, Brushes.LightGray, right - dtSz.Width - 20, y + 44);

        y += 108;

        // Customer / Vehicle metadata boxes
        g.DrawString("BILLED TO", headFont, primaryBrush, left, y);
        g.DrawString("JOB DETAILS", headFont, primaryBrush, left + width / 2 + 10, y);
        y += 22;

        g.DrawString(inv.CustomerName, headFont, darkBrush, left, y);
        g.DrawString($"Job Card: JC-{inv.BookingID:D4}", headFont, darkBrush, left + width / 2 + 10, y);
        y += 20;

        g.DrawString($"Phone: {inv.CustomerPhone}", bodyFont, mutedBrush, left, y);
        g.DrawString($"Vehicle: {inv.VehicleInfo}", bodyFont, mutedBrush, left + width / 2 + 10, y);
        y += 20;

        g.DrawString($"Payment: {inv.PaymentMethod} ({inv.PaymentStatus})", bodyFont, mutedBrush, left, y);
        g.DrawString($"Mechanic: {inv.MechanicName}", bodyFont, mutedBrush, left + width / 2 + 10, y);
        y += 34;

        // Table header
        using (var headerBgBrush = new SolidBrush(UiTheme.CanvasBg))
            g.FillRectangle(headerBgBrush, left, y, width, 28);
        g.DrawLine(linePen, left, y, right, y);
        g.DrawLine(linePen, left, y + 28, right, y + 28);

        g.DrawString("Description", headFont, darkBrush, left + 10, y + 5);
        g.DrawString("Qty", headFont, darkBrush, right - 240, y + 5);
        g.DrawString("Rate (₹)", headFont, darkBrush, right - 175, y + 5);
        g.DrawString("Amount (₹)", headFont, darkBrush, right - 95, y + 5);
        y += 36;

        // Labor line
        g.DrawString($"Service: {inv.ServiceName} (Labor)", bodyFont, darkBrush, left + 10, y);
        g.DrawString("1", bodyFont, darkBrush, right - 235, y);
        g.DrawString($"{inv.ServiceCharge:N2}", bodyFont, darkBrush, right - 175, y);
        g.DrawString($"{inv.ServiceCharge:N2}", bodyFont, darkBrush, right - 95, y);
        y += 26;
        g.DrawLine(linePen, left, y - 4, right, y - 4);

        // Spare parts lines
        if (inv.LineItems.Count > 0)
        {
            foreach (var item in inv.LineItems)
            {
                g.DrawString($"{item.PartName} [{item.PartNumber}]", bodyFont, darkBrush, left + 10, y);
                g.DrawString(item.Quantity.ToString(), bodyFont, darkBrush, right - 235, y);
                g.DrawString($"{item.UnitPrice:N2}", bodyFont, darkBrush, right - 175, y);
                g.DrawString($"{item.LineTotal:N2}", bodyFont, darkBrush, right - 95, y);
                y += 24;
                g.DrawLine(linePen, left, y - 4, right, y - 4);
            }
        }
        else if (inv.PartsCharge > 0)
        {
            g.DrawString("Spare Parts & Consumables (Summary)", bodyFont, darkBrush, left + 10, y);
            g.DrawString("1", bodyFont, darkBrush, right - 235, y);
            g.DrawString($"{inv.PartsCharge:N2}", bodyFont, darkBrush, right - 175, y);
            g.DrawString($"{inv.PartsCharge:N2}", bodyFont, darkBrush, right - 95, y);
            y += 26;
            g.DrawLine(linePen, left, y - 4, right, y - 4);
        }

        y += 24;
        int sumLeft = right - 260;
        decimal subtotal = inv.ServiceCharge + inv.PartsCharge;

        g.DrawString("Subtotal:", bodyFont, mutedBrush, sumLeft, y);
        g.DrawString(UiTheme.FormatCurrency(subtotal), bodyFont, darkBrush, right - 110, y);
        y += 24;

        g.DrawString($"Tax / GST ({inv.TaxRate:0.##}%):", bodyFont, mutedBrush, sumLeft, y);
        g.DrawString(UiTheme.FormatCurrency(inv.TaxAmount), bodyFont, darkBrush, right - 110, y);
        y += 28;

        using (var totalPen = new Pen(UiTheme.SidebarBg, 2))
            g.DrawLine(totalPen, sumLeft, y, right, y);
        y += 10;

        g.DrawString("GRAND TOTAL:", headFont, darkBrush, sumLeft, y + 3);
        g.DrawString(UiTheme.FormatCurrency(inv.TotalAmount), totalFont, primaryBrush, right - 125, y);

        y += 70;
        g.DrawLine(linePen, left, y, right, y);
        y += 14;
        string footer = "Thank you for servicing your vehicle with AutoCare Pro! Drive safely.";
        var ftSz = g.MeasureString(footer, subFont);
        g.DrawString(footer, subFont, mutedBrush, left + (width - ftSz.Width) / 2f, y);
    }

    private void ResetInvoiceForm()
    {
        _cartItems.Clear();
        RefreshCartGrid();
        _numTaxRate.Value = 18.00m;
        _cmbPaymentMethod.SelectedIndex = 0;
        _cmbPaymentStatus.SelectedIndex = 0;
        if (_cmbBooking.SelectedItem is BookingOption b)
            _numServiceCharge.Value = Math.Clamp(b.BasePrice, _numServiceCharge.Minimum, _numServiceCharge.Maximum);
    }
}

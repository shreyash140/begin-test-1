namespace VehicleServiceCenter.Models;

/// <summary>
/// Represents a registered customer record from dbo.CUSTOMER.
/// </summary>
public class Customer
{
    public int CustomerID { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    public string DisplayLabel => $"{FullName} ({Phone})";

    public override string ToString() => DisplayLabel;
}

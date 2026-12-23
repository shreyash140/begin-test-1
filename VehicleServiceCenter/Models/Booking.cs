namespace VehicleServiceCenter.Models;

/// <summary>
/// Represents a service booking / job card record from dbo.BOOKING.
/// </summary>
public class Booking
{
    public static readonly string[] ValidStatuses = ["Pending", "In Progress", "Completed"];

    public int BookingID { get; set; }
    public int CustomerID { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int VehicleID { get; set; }
    public string VehicleInfo { get; set; } = string.Empty;
    public int ServiceID { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public decimal ServiceBasePrice { get; set; }
    public int? MechanicID { get; set; }
    public string MechanicName { get; set; } = string.Empty;
    public DateTime BookingDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "Pending";
    public string Notes { get; set; } = string.Empty;

    public string JobCardCode => $"JC-{BookingID:D4}";

    public override string ToString() => $"{JobCardCode} | {CustomerName} — {VehicleInfo}";
}

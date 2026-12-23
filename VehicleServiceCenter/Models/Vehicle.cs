namespace VehicleServiceCenter.Models;

/// <summary>
/// Represents a customer-owned vehicle record from dbo.VEHICLE.
/// </summary>
public class Vehicle
{
    public int VehicleID { get; set; }
    public int CustomerID { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VIN { get; set; } = string.Empty;

    public string DisplayLabel => $"{LicensePlate} — {Make} {Model} ({Year})";

    public override string ToString() => DisplayLabel;
}

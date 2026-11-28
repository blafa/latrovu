namespace Latrovu.Core.Listings;

public static class ListingFeatures
{
    public const string Balcony = "balcony";
    public const string Terrace = "terrace";
    public const string Loggia = "loggia";
    public const string Garden = "garden";
    public const string Elevator = "elevator";
    public const string Cellar = "cellar";
    public const string OwnWashingMachine = "ownWashingMachine";
    public const string Dishwasher = "dishwasher";
    public const string Fireplace = "fireplace";
    public const string FloorHeating = "floorHeating";
    public const string WheelchairAccessible = "wheelchairAccessible";
    public const string StepFree = "stepFree";
    public const string Furnished = "furnished";
    public const string Parking = "parking";
    public const string PetsAllowed = "petsAllowed";
    public const string SmokingAllowed = "smokingAllowed";

    public static readonly IReadOnlyList<string> Amenities =
    [
        Balcony, Terrace, Garden, Elevator, Cellar, OwnWashingMachine, Dishwasher,
        Fireplace, FloorHeating, WheelchairAccessible, StepFree, Furnished, Parking
    ];

    public static readonly IReadOnlyList<string> Permissions = [PetsAllowed, SmokingAllowed];

    public static readonly IReadOnlyList<string> All = [.. Amenities, .. Permissions];
}

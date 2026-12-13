namespace beeproperties.admin.webapi.models.DTO.Response
{
    public class PropertyResponse
    {
        public string Id { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Tagline { get; set; } = string.Empty;
        public string PropertyType { get; set; } = "Residential Apartment";
        public string Status { get; set; } = "Active - Optimal";
        public string Address { get; set; } = string.Empty;
        public string Address2 { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Zip { get; set; } = string.Empty;
        public string Country { get; set; } = "India";
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string LandArea { get; set; } = string.Empty;
        public decimal? LandAreaValue { get; set; }
        public string LandAreaUnit { get; set; } = string.Empty;
        public bool HasMultipleApartments { get; set; }
        public string Image { get; set; } = string.Empty;
        public int BuiltYear { get; set; }
        public int TotalBlocks { get; set; }
        public int TotalFloors { get; set; }
        public int TotalFlats { get; set; }
        public int OccupiedFlats { get; set; }
        public int VacantFlats { get; set; }
        public int ActiveMaintenance { get; set; }
        public string RwaStatus { get; set; } = "Not Registered";
        public double OccupancyPercentage => TotalFlats > 0 ? Math.Round(((double)OccupiedFlats / TotalFlats) * 100, 1) : 0;
    }

    public class PropertyDetailResponse : PropertyResponse
    {
        public string Description { get; set; } = string.Empty;
        public string RegistrationNumber { get; set; } = string.Empty;
        public string PropertyManager { get; set; } = string.Empty;
        public string PropertyManagerContact { get; set; } = string.Empty;
        public string EmergencyContact { get; set; } = string.Empty;
        public string InternalNotes { get; set; } = string.Empty;
        public string MapLink { get; set; } = string.Empty;
        public double Rating { get; set; }
        public string AccentColor { get; set; } = string.Empty;
        public string BadgeColor { get; set; } = string.Empty;
        public string ArchitecturalStyle { get; set; } = string.Empty;
        public List<string> AdditionalImages { get; set; } = new();
        public List<string> Features { get; set; } = new();
        public List<PropertyApartmentDto> Apartments { get; set; } = new();
        public List<PropertyBlockDetailDto> Blocks { get; set; } = new();
        public List<PropertyDocumentDto> Documents { get; set; } = new();
        public List<PropertyParkingLevelDto> ParkingLevels { get; set; } = new();
        public List<PropertyLiftDto> Lifts { get; set; } = new();
        public List<PropertyCommonAreaDto> CommonAreas { get; set; } = new();
        public RwaDetailResponseDto? Rwa { get; set; }
    }

    public class PropertyCommonAreaDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = "Other Common Areas";
        public string Location { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string Status { get; set; } = "Operational";
    }

    public class PropertyApartmentDto
    {
        public string Id { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class PropertyBlockDetailDto
    {
        public string Id { get; set; } = string.Empty;
        public string? ApartmentId { get; set; }
        public string? ApartmentCode { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Wing { get; set; } = string.Empty;
        public int Elevators { get; set; }
        public string PowerBackup { get; set; } = string.Empty;
        public string Security { get; set; } = string.Empty;
        public int FloorsCount { get; set; }
        public int FlatsCount { get; set; }
        public int OccupiedFlats { get; set; }
        public int VacantFlats { get; set; }
        public int ActiveMaintenance { get; set; }
        public string Status { get; set; } = "Operational";
        public List<string> AssignedAgencies { get; set; } = new();
        public List<FloorDto> Floors { get; set; } = new();
        public List<PropertyLiftDto> Lifts { get; set; } = new();
    }

    public class PropertyParkingSlotDto
    {
        public string Id { get; set; } = string.Empty;
        public string Category { get; set; } = "Four-Wheeler Parking";
        public string SlotNumber { get; set; } = string.Empty;
        public string Status { get; set; } = "Available";
        public string AssignmentScope { get; set; } = "Unassigned";
        public string? ApartmentId { get; set; }
        public string? ApartmentName { get; set; }
        public string? FlatId { get; set; }
        public string? FlatNumber { get; set; }
        public string? AssignedTo { get; set; }
    }

    public class PropertyParkingLevelDto
    {
        public string Id { get; set; } = string.Empty;
        public string? ApartmentId { get; set; }
        public string? ApartmentCode { get; set; }
        public string? BlockId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string LevelCode { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public int TwoWheelerCapacity { get; set; }
        public int FourWheelerCapacity { get; set; }
        public int VisitorCapacity { get; set; }
        public List<PropertyParkingSlotDto> Slots { get; set; } = new();
    }

    public class PropertyLiftDto
    {
        public string Id { get; set; } = string.Empty;
        public string? BlockId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string LiftType { get; set; } = "Passenger Lift";
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = "Operational";
    }

    public class PropertySummaryDto
    {
        public int TotalProperties { get; set; }
        public int TotalBlocks { get; set; }
        public int TotalFloors { get; set; }
        public int TotalFlats { get; set; }
        public int OccupiedFlats { get; set; }
        public int VacantFlats { get; set; }
        public double OccupancyRate { get; set; }
        public int ActiveMaintenanceRequests { get; set; }
    }
}

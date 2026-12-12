namespace beeproperties.admin.webapi.repository.Entities
{
    public class CommunityAmenityEntity
    {
        public string Id { get; set; } = string.Empty;
        public string? CommunityId { get; set; }
        public string? PropertyId { get; set; }
        public string? PropertyName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Desc { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Capacity { get; set; } = string.Empty;
        public string Timings { get; set; } = string.Empty;
        public string Rate { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string SlotsJson { get; set; } = string.Empty;
        public string Status { get; set; } = "Available";
    }
}


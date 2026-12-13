using System.Data;
using System.Text.Json;
using beeproperties.admin.webapi.repository.Entities;
using Dapper;
using Microsoft.Data.SqlClient;

namespace beeproperties.admin.webapi.repository.Helpers
{
    internal static class RepositorySqlHelper
    {
        public static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public static List<T> DeserializeList<T>(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<T>();
            try
            {
                return JsonSerializer.Deserialize<List<T>>(json, JsonOpts) ?? new List<T>();
            }
            catch
            {
                return new List<T>();
            }
        }

        public static T? DeserializeObj<T>(string? json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(json, JsonOpts);
            }
            catch
            {
                return null;
            }
        }

        public static string? SerializeOrNull<T>(T? value) where T : class
        {
            return value == null ? null : JsonSerializer.Serialize(value, JsonOpts);
        }

        // ==========================================
        // Community Hydration
        // ==========================================
        public static async Task<List<CommunityEntity>> ReadCommunitiesAsync(SqlMapper.GridReader multi)
        {
            var rows = (await multi.ReadAsync<CommunityRow>()).ToList();
            var amenities = (await multi.ReadAsync<AmenityRow>()).ToList();

            var amenityMap = amenities
                .GroupBy(a => a.CommunityDbId)
                .ToDictionary(g => g.Key, g => g.Select(a => new CommunityAmenityEntity
                {
                    Id = a.Id,
                    Name = a.Name,
                    Category = a.Category,
                    Desc = a.Desc,
                    Icon = a.Icon
                }).ToList());

            return rows.Select(r => new CommunityEntity
            {
                Id = string.IsNullOrWhiteSpace(r.Code) ? r.Id : r.Code,
                Name = r.Name,
                Tagline = r.Tagline,
                Description = r.Description,
                Address = r.Address,
                City = r.City,
                State = r.State,
                Zip = r.Zip,
                AerialImage = r.AerialImage,
                TotalApartments = r.TotalProperties,
                TotalBlocks = r.TotalBlocks,
                TotalFloors = r.TotalFloors,
                TotalFlats = r.TotalFlats,
                Valuation = r.Valuation,
                Established = r.EstablishedYear,
                Amenities = amenityMap.TryGetValue(r.DbId, out var list) ? list : new List<CommunityAmenityEntity>(),
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                IsDeleted = r.IsDeleted
            }).ToList();
        }

        public static async Task<CommunityEntity?> LoadCommunityByIdAsync(SqlConnection conn, string id, CancellationToken cancellationToken)
        {
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Community].[usp_GetCommunityById]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            var items = await ReadCommunitiesAsync(multi);
            return items.FirstOrDefault();
        }

        // ==========================================
        // Property Hydration
        // ==========================================
        public static async Task<List<PropertyEntity>> ReadPropertiesAsync(SqlMapper.GridReader multi)
        {
            var propRows = (await multi.ReadAsync<PropertyRow>()).ToList();
            var blockRows = (await multi.ReadAsync<BlockRow>()).ToList();
            var floorRows = (await multi.ReadAsync<FloorRow>()).ToList();
            var flatRows = (await multi.ReadAsync<FlatRow>()).ToList();
            var docRows = (await multi.ReadAsync<PropertyDocRow>()).ToList();
            var rwaRows = (await multi.ReadAsync<RwaRow>()).ToList();
            var rwaMemberRows = (await multi.ReadAsync<RwaMemberRow>()).ToList();
            var aptRows = (await multi.ReadAsync<PropertyApartmentRow>()).ToList();
            var parkingLevelRows = !multi.IsConsumed ? (await multi.ReadAsync<ParkingLevelRow>()).ToList() : new List<ParkingLevelRow>();
            var parkingSlotRows = !multi.IsConsumed ? (await multi.ReadAsync<ParkingSlotRow>()).ToList() : new List<ParkingSlotRow>();
            var liftRows = !multi.IsConsumed ? (await multi.ReadAsync<LiftRow>()).ToList() : new List<LiftRow>();
            var commonAreaRows = !multi.IsConsumed ? (await multi.ReadAsync<CommonAreaRow>()).ToList() : new List<CommonAreaRow>();

            var flatsByFloor = flatRows
                .GroupBy(f => f.FloorDbId)
                .ToDictionary(g => g.Key, g => g.Select(f => new PropertyFlatEntity
                {
                    Id = f.Id,
                    Number = f.Number,
                    Status = f.Status,
                    ResidentType = f.ResidentType,
                    ResidentName = f.ResidentName,
                    Phone = f.Phone,
                    Email = f.Email,
                    BhkType = f.BhkType,
                    CarpetAreaSqFt = f.CarpetAreaSqFt,
                    IsHidden = f.IsHidden,
                    ActiveMaintenance = f.ActiveMaintenance
                }).ToList());

            var floorsByBlock = floorRows
                .GroupBy(flr => flr.BlockDbId)
                .ToDictionary(g => g.Key, g => g.Select(flr =>
                {
                    var flats = flatsByFloor.TryGetValue(flr.DbId, out var fl) ? fl : new List<PropertyFlatEntity>();
                    var occ = flats.Count(x => string.Equals(x.Status, "Occupied", StringComparison.OrdinalIgnoreCase));
                    return new PropertyFloorEntity
                    {
                        Id = flr.Id,
                        FloorNumber = flr.FloorNumber,
                        Name = flr.Name,
                        Flats = flats,
                        TotalFlats = flats.Count,
                        OccupiedFlats = occ,
                        VacantFlats = flats.Count - occ,
                        ActiveMaintenance = flats.Sum(x => x.ActiveMaintenance)
                    };
                }).ToList());

            var aptById = aptRows.ToDictionary(a => a.DbId, a => a);

            var blockLiftsByBlockDbId = liftRows
                .Where(l => l.BlockDbId.HasValue)
                .GroupBy(l => l.BlockDbId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(l => new PropertyLiftEntity
                {
                    Id = l.Id,
                    BlockId = l.BlockId,
                    Name = l.Name,
                    LiftType = l.LiftType,
                    Description = l.Description,
                    Status = l.Status
                }).ToList());

            var blocksByProp = blockRows
                .GroupBy(b => b.PropertyDbId)
                .ToDictionary(g => g.Key, g => g.Select(b =>
                {
                    var floors = floorsByBlock.TryGetValue(b.DbId, out var fls) ? fls : new List<PropertyFloorEntity>();
                    var blockLifts = blockLiftsByBlockDbId.TryGetValue(b.DbId, out var blfs) ? blfs : new List<PropertyLiftEntity>();
                    var flatsCount = floors.Sum(x => x.TotalFlats);
                    var occ = floors.Sum(x => x.OccupiedFlats);
                    string? aptCode = null;
                    if (b.ApartmentDbId.HasValue && aptById.TryGetValue(b.ApartmentDbId.Value, out var matchedApt))
                    {
                        aptCode = matchedApt.Code;
                    }
                    return new PropertyBlockEntity
                    {
                        Id = b.Id,
                        ApartmentId = b.ApartmentId,
                        ApartmentCode = aptCode,
                        Code = b.Code,
                        Name = b.Name,
                        Wing = b.Wing,
                        Elevators = b.Elevators > 0 ? b.Elevators : blockLifts.Count,
                        PowerBackup = b.PowerBackup,
                        Security = b.Security,
                        Status = b.Status,
                        Floors = floors,
                        Lifts = blockLifts,
                        FloorsCount = floors.Count,
                        FlatsCount = flatsCount,
                        OccupiedFlats = occ,
                        VacantFlats = flatsCount - occ,
                        ActiveMaintenance = b.ActiveMaintenance
                    };
                }).ToList());

            var docsByProp = docRows
                .GroupBy(d => d.PropertyDbId)
                .ToDictionary(g => g.Key, g => g.Select(d => new PropertyDocumentEntity
                {
                    Id = d.Id,
                    PropertyId = d.PropertyId,
                    Name = d.Name,
                    Category = d.Category,
                    FileUrl = d.FileUrl,
                    FileType = d.FileType,
                    FileSizeBytes = d.FileSizeBytes,
                    FileSize = FormatBytes(d.FileSizeBytes),
                    Description = d.Description,
                    UploadDate = d.UploadDate
                }).ToList());

            var membersByRwa = rwaMemberRows
                .GroupBy(m => m.RwaDbId)
                .ToDictionary(g => g.Key, g => g.Select(m => new PropertyRwaMemberEntity
                {
                    Id = m.Id,
                    PropertyId = m.PropertyId,
                    PropertyName = m.PropertyName,
                    BlockId = m.BlockId,
                    BlockName = m.BlockName,
                    Name = m.Name,
                    Role = m.Role,
                    Flat = m.Flat,
                    Phone = m.Phone,
                    Email = m.Email,
                    ImageUrl = m.ImageUrl,
                    Status = string.IsNullOrWhiteSpace(m.Status) ? "Active" : m.Status,
                    MembershipStartDate = m.MembershipStartDate,
                    MembershipEndDate = m.MembershipEndDate,
                    HasCustomPassword = m.HasCustomPassword
                }).ToList());

            var rwaByProp = rwaRows.ToDictionary(r => r.PropertyDbId, r =>
            {
                var committee = membersByRwa.TryGetValue(r.DbId, out var mems) ? mems : new List<PropertyRwaMemberEntity>();
                return new PropertyRwaEntity
                {
                    Status = r.Status,
                    Name = r.Name,
                    RegNumber = r.RegNumber,
                    RegDate = r.RegDate,
                    President = r.President,
                    Secretary = r.Secretary,
                    Treasurer = r.Treasurer,
                    ContactPhone = r.ContactPhone,
                    ContactEmail = r.ContactEmail,
                    OfficeHours = r.OfficeHours,
                    Username = r.Username,
                    PasswordHash = r.PasswordHash,
                    TotalMembers = committee.Count,
                    Committee = committee
                };
            });

            var aptsByProp = aptRows
                .GroupBy(a => a.PropertyDbId)
                .ToDictionary(g => g.Key, g => g.Select(a => new PropertyApartmentEntity
                {
                    Id = a.Id,
                    Code = a.Code,
                    Name = a.Name,
                    Description = a.Description
                }).ToList());

            var slotsByLevel = parkingSlotRows
                .GroupBy(s => s.ParkingLevelDbId)
                .ToDictionary(g => g.Key, g => g.Select(s => new PropertyParkingSlotEntity
                {
                    Id = s.Id,
                    Category = s.Category,
                    SlotNumber = s.SlotNumber,
                    Status = s.Status,
                    AssignmentScope = string.IsNullOrWhiteSpace(s.AssignmentScope) ? "Unassigned" : s.AssignmentScope,
                    ApartmentId = s.ApartmentId,
                    ApartmentName = s.ApartmentName,
                    FlatId = s.FlatId,
                    FlatNumber = s.FlatNumber,
                    AssignedTo = s.AssignedTo
                }).ToList());

            var parkingByProp = parkingLevelRows
                .GroupBy(pl => pl.PropertyDbId)
                .ToDictionary(g => g.Key, g => g.Select(pl => new PropertyParkingLevelEntity
                {
                    Id = pl.Id,
                    ApartmentId = pl.ApartmentId,
                    ApartmentCode = pl.ApartmentCode,
                    BlockId = pl.BlockId,
                    Name = pl.Name,
                    LevelCode = pl.LevelCode,
                    SortOrder = pl.SortOrder,
                    TwoWheelerCapacity = pl.TwoWheelerCapacity,
                    FourWheelerCapacity = pl.FourWheelerCapacity,
                    VisitorCapacity = pl.VisitorCapacity,
                    Slots = slotsByLevel.TryGetValue(pl.DbId, out var slList) ? slList : new List<PropertyParkingSlotEntity>()
                }).ToList());

            var commonAreasByProp = commonAreaRows
                .GroupBy(ca => ca.PropertyDbId)
                .ToDictionary(g => g.Key, g => g.Select(ca => new PropertyCommonAreaEntity
                {
                    Id = ca.Id,
                    Name = ca.Name,
                    Category = ca.Category,
                    Location = ca.Location,
                    Details = ca.Details,
                    Status = ca.Status
                }).ToList());

            var propLiftsByProp = liftRows
                .Where(l => !l.BlockDbId.HasValue)
                .GroupBy(l => l.PropertyDbId)
                .ToDictionary(g => g.Key, g => g.Select(l => new PropertyLiftEntity
                {
                    Id = l.Id,
                    BlockId = l.BlockId,
                    Name = l.Name,
                    LiftType = l.LiftType,
                    Description = l.Description,
                    Status = l.Status
                }).ToList());

            return propRows.Select(p =>
            {
                var blocks = blocksByProp.TryGetValue(p.DbId, out var blks) ? blks : new List<PropertyBlockEntity>();
                var docs = docsByProp.TryGetValue(p.DbId, out var dcs) ? dcs : new List<PropertyDocumentEntity>();
                var apts = aptsByProp.TryGetValue(p.DbId, out var apList) ? apList : new List<PropertyApartmentEntity>();
                var parkingLevels = parkingByProp.TryGetValue(p.DbId, out var plList) ? plList : new List<PropertyParkingLevelEntity>();
                var lifts = propLiftsByProp.TryGetValue(p.DbId, out var lList) ? lList : new List<PropertyLiftEntity>();
                var commonAreas = commonAreasByProp.TryGetValue(p.DbId, out var caList) ? caList : new List<PropertyCommonAreaEntity>();
                rwaByProp.TryGetValue(p.DbId, out var rwa);

                var totalFlats = blocks.Sum(b => b.FlatsCount);
                var occ = blocks.Sum(b => b.OccupiedFlats);

                return new PropertyEntity
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    Tagline = p.Tagline,
                    PropertyType = p.PropertyType,
                    Status = p.Status,
                    Address = p.Address,
                    Address2 = p.Address2,
                    City = p.City,
                    State = p.State,
                    Zip = p.Zip,
                    Country = p.Country,
                    MapLink = p.MapLink,
                    Latitude = p.Latitude,
                    Longitude = p.Longitude,
                    Image = p.Image,
                    AdditionalImages = DeserializeList<string>(p.AdditionalImagesJson),
                    BuiltYear = p.BuiltYear,
                    RegistrationNumber = p.RegistrationNumber,
                    LandArea = p.LandArea,
                    LandAreaValue = p.LandAreaValue,
                    LandAreaUnit = p.LandAreaUnit,
                    HasMultipleApartments = p.HasMultipleApartments,
                    Description = p.Description,
                    PropertyManager = p.PropertyManager,
                    PropertyManagerContact = p.PropertyManagerContact,
                    EmergencyContact = p.EmergencyContact,
                    InternalNotes = p.InternalNotes,
                    Rating = p.Rating,
                    AccentColor = p.AccentColor,
                    BadgeColor = p.BadgeColor,
                    ArchitecturalStyle = p.ArchitecturalStyle,
                    Features = DeserializeList<string>(p.FeaturesJson),
                    Apartments = apts,
                    Blocks = blocks,
                    Documents = docs,
                    ParkingLevels = parkingLevels,
                    Lifts = lifts,
                    CommonAreas = commonAreas,
                    Rwa = rwa,
                    RwaStatus = rwa?.Status ?? "Not Registered",
                    TotalBlocks = blocks.Count,
                    TotalFloors = blocks.Sum(b => b.FloorsCount),
                    TotalFlats = totalFlats,
                    OccupiedFlats = occ,
                    VacantFlats = totalFlats - occ,
                    ActiveMaintenance = p.ActiveMaintenance,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    IsDeleted = p.IsDeleted
                };
            }).ToList();
        }

        public static async Task<PropertyEntity?> LoadPropertyByIdAsync(SqlConnection conn, string id, CancellationToken cancellationToken)
        {
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Property].[usp_GetPropertyById]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            var items = await ReadPropertiesAsync(multi);
            return items.FirstOrDefault();
        }

        // ==========================================
        // Agency Hydration
        // ==========================================
        public static async Task<List<AgencyEntity>> ReadAgenciesAsync(SqlMapper.GridReader multi)
        {
            var agencyRows = (await multi.ReadAsync<AgencyRow>()).ToList();
            var personnelRows = (await multi.ReadAsync<AgencyPersonnelRow>()).ToList();
            var serviceRows = (await multi.ReadAsync<AgencyServiceRow>()).ToList();
            var docRows = (await multi.ReadAsync<AgencyDocRow>()).ToList();
            var paRows = (await multi.ReadAsync<AgencyPaRow>()).ToList();
            var histRows = (await multi.ReadAsync<AgencyHistRow>()).ToList();

            var persByAg = personnelRows
                .GroupBy(p => p.AgencyDbId)
                .ToDictionary(g => g.Key, g => g.Select(p => new AgencyPersonnelEntity
                {
                    Id = p.Id,
                    Name = p.Name,
                    Role = p.Role,
                    Experience = p.Experience,
                    Status = p.Status,
                    CurrentShift = p.CurrentShift,
                    Phone = p.Phone,
                    Email = p.Email
                }).ToList());

            var svcByAg = serviceRows
                .GroupBy(s => s.AgencyDbId)
                .ToDictionary(g => g.Key, g => g.Select(s => new AgencyServiceEntity
                {
                    Id = s.Id,
                    Category = s.Category,
                    Specialization = s.Specialization,
                    Description = s.Description,
                    CoverageArea = s.CoverageArea,
                    ExperienceYears = s.ExperienceYears,
                    Certifications = s.Certifications,
                    Availability = s.Availability
                }).ToList());

            var docByAg = docRows
                .GroupBy(d => d.AgencyDbId)
                .ToDictionary(g => g.Key, g => g.Select(d => new AgencyDocumentEntity
                {
                    Id = d.Id,
                    DocumentType = d.DocumentType,
                    FileName = Path.GetFileName(d.FileUrl ?? string.Empty),
                    FileUrl = d.FileUrl ?? string.Empty,
                    UploadDate = d.UploadDate ?? string.Empty,
                    ExpiryDate = d.ExpiryDate,
                    VerificationStatus = d.VerificationStatus,
                    Remarks = d.Remarks
                }).ToList());

            var paByAg = paRows
                .GroupBy(pa => pa.AgencyDbId)
                .ToDictionary(g => g.Key, g => g.Select(pa => new AgencyPropertyAssignmentEntity
                {
                    Id = pa.Id,
                    Organization = pa.Organization,
                    PropertyId = pa.PropertyId,
                    PropertyName = pa.PropertyName,
                    PropertyCode = pa.PropertyCode,
                    PropertyType = pa.PropertyType,
                    PropertyAddress = pa.PropertyAddress,
                    City = pa.City,
                    State = pa.State,
                    AssignmentType = pa.AssignmentType,
                    AssignedBlocks = DeserializeList<string>(pa.AssignedBlocksJson),
                    AssignedFloorsZones = pa.AssignedFloorsZones,
                    AssignedFacilitiesAreas = DeserializeList<string>(pa.AssignedFacilitiesAreasJson),
                    StartDate = pa.StartDate,
                    EndDate = pa.EndDate,
                    RequestedServices = DeserializeList<string>(pa.RequestedServicesJson),
                    ApprovedServices = DeserializeList<string>(pa.ApprovedServicesJson),
                    ApprovedBlocks = DeserializeList<string>(pa.ApprovedBlocksJson),
                    PropertyContactPerson = pa.PropertyContactPerson,
                    PropertyContactNumber = pa.PropertyContactNumber,
                    PropertyManagerSponsor = pa.PropertyManagerSponsor,
                    SupportingDocs = DeserializeList<string>(pa.SupportingDocsJson),
                    Reason = pa.Reason,
                    Status = pa.Status,
                    ReviewDate = pa.ReviewDate,
                    Reviewer = pa.Reviewer,
                    Comments = pa.Comments,
                    Restrictions = pa.Restrictions
                }).ToList());

            var histByAg = histRows
                .GroupBy(h => h.AgencyDbId)
                .ToDictionary(g => g.Key, g => g.Select(h => new AgencyApprovalHistoryEntity
                {
                    Id = h.Id,
                    Timestamp = h.Timestamp,
                    Type = h.Type,
                    Decision = h.Decision,
                    Reviewer = h.Reviewer,
                    Comments = h.Comments,
                    ChangesRequested = h.ChangesRequested
                }).ToList());

            return agencyRows.Select(a =>
            {
                var pers = persByAg.TryGetValue(a.DbId, out var ps) ? ps : new List<AgencyPersonnelEntity>();
                var pas = paByAg.TryGetValue(a.DbId, out var paList) ? paList : new List<AgencyPropertyAssignmentEntity>();

                return new AgencyEntity
                {
                    Id = a.Id,
                    Name = a.Name,
                    Category = a.Category,
                    Categories = DeserializeList<string>(a.CategoriesJson),
                    LogoText = a.LogoText,
                    ContactPerson = a.ContactPerson,
                    Phone = a.Phone,
                    Email = a.Email,
                    AgreementStatus = a.AgreementStatus,
                    AvailabilityStatus = a.AvailabilityStatus,
                    TotalPersonnel = pers.Count,
                    AllocatedPersonnel = pers.Count(x => x.Status.Equals("Assigned", StringComparison.OrdinalIgnoreCase) || x.Status.Equals("Allocated", StringComparison.OrdinalIgnoreCase) || x.Status.Equals("On Duty", StringComparison.OrdinalIgnoreCase)),
                    AvailablePersonnel = pers.Count(x => x.Status.Equals("Available", StringComparison.OrdinalIgnoreCase)),
                    OnLeavePersonnel = pers.Count(x => x.Status.Equals("On Leave", StringComparison.OrdinalIgnoreCase)),
                    ActiveAssignmentsCount = pas.Count(x => x.Status.StartsWith("Approved", StringComparison.OrdinalIgnoreCase)),
                    RegistrationRefNumber = a.RegistrationRefNumber,
                    RegistrationStatus = a.RegistrationStatus,
                    SubmissionDate = a.SubmissionDate,
                    TermsAccepted = a.TermsAccepted,
                    DeclarationAccepted = a.DeclarationAccepted,
                    Agent = DeserializeObj<AgencyAgentEntity>(a.AgentJson),
                    Company = DeserializeObj<AgencyCompanyEntity>(a.CompanyJson),
                    Contacts = DeserializeObj<AgencyContactsEntity>(a.ContactsJson),
                    Personnel = pers,
                    Services = svcByAg.TryGetValue(a.DbId, out var svcs) ? svcs : new List<AgencyServiceEntity>(),
                    Documents = docByAg.TryGetValue(a.DbId, out var docs) ? docs : new List<AgencyDocumentEntity>(),
                    PropertyAssignments = pas,
                    ApprovalHistory = histByAg.TryGetValue(a.DbId, out var hist) ? hist : new List<AgencyApprovalHistoryEntity>(),
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt,
                    IsDeleted = a.IsDeleted
                };
            }).ToList();
        }

        public static async Task<AgencyEntity?> LoadAgencyByIdAsync(SqlConnection conn, string id, CancellationToken cancellationToken)
        {
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Agency].[usp_GetAgencyById]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            var items = await ReadAgenciesAsync(multi);
            return items.FirstOrDefault();
        }

        // ==========================================
        // Maintenance Hydration
        // ==========================================
        public static async Task<List<MaintenanceRequestEntity>> ReadMaintenanceRequestsAsync(SqlMapper.GridReader multi)
        {
            var reqRows = (await multi.ReadAsync<MaintReqRow>()).ToList();
            var persRows = (await multi.ReadAsync<MaintPersRow>()).ToList();
            var fbRows = (await multi.ReadAsync<MaintFbRow>()).ToList();

            var persByReq = persRows
                .GroupBy(p => p.RequestDbId)
                .ToDictionary(g => g.Key, g => g.Select(p => p.PersonnelName).ToList());

            var fbByReq = fbRows
                .GroupBy(f => f.RequestDbId)
                .ToDictionary(g => g.Key, g => g.Select(f => new MaintenanceFeedbackEntity
                {
                    Id = f.Id,
                    MaintenanceRequestId = f.MaintenanceRequestId,
                    AdminName = f.AdminName,
                    Message = f.Message,
                    Timestamp = f.Timestamp,
                    Status = f.Status
                }).ToList());

            return reqRows.Select(r => new MaintenanceRequestEntity
            {
                Id = r.Id,
                TicketNumber = r.TicketNumber,
                Title = r.Title,
                Description = r.Description,
                Category = r.Category,
                Priority = r.Priority,
                Status = r.Status,
                ReportedDate = r.ReportedDate ?? string.Empty,
                PropertyId = r.PropertyId,
                PropertyName = r.PropertyName,
                BlockId = r.BlockId,
                BlockName = r.BlockName,
                FloorId = r.FloorId,
                FloorName = r.FloorName,
                FlatNumber = r.FlatNumber,
                LocationDescription = r.LocationDescription,
                ReportedBy = r.ReportedBy,
                Attachments = DeserializeList<MaintenanceAttachmentEntity>(r.AttachmentsJson),
                AssignedAgencyId = r.AssignedAgencyId,
                AssignedAgencyName = r.AssignedAgencyName,
                AssignedPersonnel = persByReq.TryGetValue(r.DbId, out var pList) ? pList : new List<string>(),
                ScheduledDate = r.ScheduledDate,
                ScheduledTime = r.ScheduledTime,
                ResolutionNotes = r.ResolutionNotes,
                CompletedDate = r.CompletedDate,
                AdminFeedback = fbByReq.TryGetValue(r.DbId, out var fbList) ? fbList : new List<MaintenanceFeedbackEntity>(),
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                IsDeleted = r.IsDeleted
            }).ToList();
        }

        public static async Task<MaintenanceRequestEntity?> LoadMaintenanceByIdAsync(SqlConnection conn, string id, CancellationToken cancellationToken)
        {
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Maintenance].[usp_GetRequestById]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            var items = await ReadMaintenanceRequestsAsync(multi);
            return items.FirstOrDefault();
        }

        // ==========================================
        // Security Hydration
        // ==========================================
        public static async Task<List<SecurityDeploymentEntity>> ReadSecurityDeploymentsAsync(SqlMapper.GridReader multi)
        {
            var depRows = (await multi.ReadAsync<SecDepRow>()).ToList();
            var persRows = (await multi.ReadAsync<SecPersRow>()).ToList();

            var persByDep = persRows
                .GroupBy(p => p.DeploymentDbId)
                .ToDictionary(g => g.Key, g => g.Select(p => p.GuardName).ToList());

            return depRows.Select(d => new SecurityDeploymentEntity
            {
                Id = d.Id,
                PropertyId = d.PropertyId,
                PropertyName = d.PropertyName,
                AgencyId = d.AgencyId,
                AgencyName = d.AgencyName,
                BlockName = d.BlockName,
                Shift = d.Shift,
                RequiredGuards = d.RequiredGuards,
                AllocatedGuards = d.AllocatedGuards,
                PersonnelNames = persByDep.TryGetValue(d.DbId, out var pList) ? pList : new List<string>(),
                StartDate = d.StartDate ?? string.Empty,
                EndDate = d.EndDate,
                Status = d.Status,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt,
                IsDeleted = d.IsDeleted
            }).ToList();
        }

        public static async Task<SecurityDeploymentEntity?> LoadSecurityByIdAsync(SqlConnection conn, string id, CancellationToken cancellationToken)
        {
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[SecurityOps].[usp_GetDeploymentById]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            var items = await ReadSecurityDeploymentsAsync(multi);
            return items.FirstOrDefault();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024 * 1024):0.#} GB";
            if (bytes >= 1024L * 1024) return $"{bytes / (1024.0 * 1024):0.#} MB";
            if (bytes >= 1024L) return $"{bytes / 1024.0:0.#} KB";
            return $"{bytes} B";
        }

        // Internal Dapper Row DTOs
        private sealed class CommunityRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Tagline { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
            public string State { get; set; } = string.Empty;
            public string Zip { get; set; } = string.Empty;
            public string AerialImage { get; set; } = string.Empty;
            public int TotalProperties { get; set; }
            public int TotalBlocks { get; set; }
            public int TotalFloors { get; set; }
            public int TotalFlats { get; set; }
            public string Valuation { get; set; } = string.Empty;
            public int EstablishedYear { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public bool IsDeleted { get; set; }
        }

        private sealed class AmenityRow
        {
            public string Id { get; set; } = string.Empty;
            public int CommunityDbId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Desc { get; set; } = string.Empty;
            public string Icon { get; set; } = string.Empty;
        }

        private sealed class PropertyRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Tagline { get; set; } = string.Empty;
            public string PropertyType { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string Address2 { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
            public string State { get; set; } = string.Empty;
            public string Zip { get; set; } = string.Empty;
            public string Country { get; set; } = string.Empty;
            public string MapLink { get; set; } = string.Empty;
            public decimal? Latitude { get; set; }
            public decimal? Longitude { get; set; }
            public string Image { get; set; } = string.Empty;
            public string? AdditionalImagesJson { get; set; }
            public int BuiltYear { get; set; }
            public string RegistrationNumber { get; set; } = string.Empty;
            public string LandArea { get; set; } = string.Empty;
            public decimal? LandAreaValue { get; set; }
            public string LandAreaUnit { get; set; } = string.Empty;
            public bool HasMultipleApartments { get; set; }
            public string Description { get; set; } = string.Empty;
            public string PropertyManager { get; set; } = string.Empty;
            public string PropertyManagerContact { get; set; } = string.Empty;
            public string EmergencyContact { get; set; } = string.Empty;
            public string InternalNotes { get; set; } = string.Empty;
            public double Rating { get; set; }
            public string AccentColor { get; set; } = string.Empty;
            public string BadgeColor { get; set; } = string.Empty;
            public string ArchitecturalStyle { get; set; } = string.Empty;
            public string? FeaturesJson { get; set; }
            public int ActiveMaintenance { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public bool IsDeleted { get; set; }
        }

        private sealed class BlockRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int PropertyDbId { get; set; }
            public string? ApartmentId { get; set; }
            public int? ApartmentDbId { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Wing { get; set; } = string.Empty;
            public int Elevators { get; set; }
            public string PowerBackup { get; set; } = string.Empty;
            public string Security { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public int ActiveMaintenance { get; set; }
        }

        private sealed class PropertyApartmentRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int PropertyDbId { get; set; }
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
        }

        private sealed class FloorRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int BlockDbId { get; set; }
            public int FloorNumber { get; set; }
            public string Name { get; set; } = string.Empty;
        }

        private sealed class FlatRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int FloorDbId { get; set; }
            public string Number { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string? BhkType { get; set; }
            public decimal? CarpetAreaSqFt { get; set; }
            public bool IsHidden { get; set; }
            public string? ResidentType { get; set; }
            public string? ResidentName { get; set; }
            public string? Phone { get; set; }
            public string? Email { get; set; }
            public int ActiveMaintenance { get; set; }
        }

        private sealed class PropertyDocRow
        {
            public string Id { get; set; } = string.Empty;
            public int PropertyDbId { get; set; }
            public string PropertyId { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string FileUrl { get; set; } = string.Empty;
            public string FileType { get; set; } = string.Empty;
            public long FileSizeBytes { get; set; }
            public string Description { get; set; } = string.Empty;
            public string UploadDate { get; set; } = string.Empty;
        }

        private sealed class RwaRow
        {
            public int DbId { get; set; }
            public int PropertyDbId { get; set; }
            public string Status { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string RegNumber { get; set; } = string.Empty;
            public string RegDate { get; set; } = string.Empty;
            public string President { get; set; } = string.Empty;
            public string Secretary { get; set; } = string.Empty;
            public string Treasurer { get; set; } = string.Empty;
            public string ContactPhone { get; set; } = string.Empty;
            public string ContactEmail { get; set; } = string.Empty;
            public string OfficeHours { get; set; } = string.Empty;
            public string? Username { get; set; }
            public string? PasswordHash { get; set; }
        }

        private sealed class RwaMemberRow
        {
            public string Id { get; set; } = string.Empty;
            public int RwaDbId { get; set; }
            public string PropertyId { get; set; } = string.Empty;
            public string? PropertyName { get; set; }
            public string? BlockId { get; set; }
            public string? BlockName { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public string Flat { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? ImageUrl { get; set; }
            public string Status { get; set; } = "Active";
            public string? MembershipStartDate { get; set; }
            public string? MembershipEndDate { get; set; }
            public bool HasCustomPassword { get; set; }
        }

        private sealed class ParkingLevelRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int PropertyDbId { get; set; }
            public int? ApartmentDbId { get; set; }
            public string? ApartmentId { get; set; }
            public string? ApartmentCode { get; set; }
            public int? BlockDbId { get; set; }
            public string? BlockId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string LevelCode { get; set; } = string.Empty;
            public int SortOrder { get; set; }
            public int TwoWheelerCapacity { get; set; }
            public int FourWheelerCapacity { get; set; }
            public int VisitorCapacity { get; set; }
        }

        private sealed class ParkingSlotRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int ParkingLevelDbId { get; set; }
            public int PropertyDbId { get; set; }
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

        private sealed class LiftRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int PropertyDbId { get; set; }
            public int? BlockDbId { get; set; }
            public string? BlockId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string LiftType { get; set; } = "Passenger Lift";
            public string Description { get; set; } = string.Empty;
            public string Status { get; set; } = "Operational";
        }

        private sealed class CommonAreaRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public int PropertyDbId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = "Other Common Areas";
            public string Location { get; set; } = string.Empty;
            public string Details { get; set; } = string.Empty;
            public string Status { get; set; } = "Operational";
        }

        private sealed class AgencyRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public string? AgencyCode { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string? CategoriesJson { get; set; }
            public string LogoText { get; set; } = string.Empty;
            public string ContactPerson { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string AgreementStatus { get; set; } = string.Empty;
            public string AvailabilityStatus { get; set; } = string.Empty;
            public string RegistrationRefNumber { get; set; } = string.Empty;
            public string RegistrationStatus { get; set; } = string.Empty;
            public string SubmissionDate { get; set; } = string.Empty;
            public bool TermsAccepted { get; set; }
            public bool DeclarationAccepted { get; set; }
            public string? AgentJson { get; set; }
            public string? CompanyJson { get; set; }
            public string? ContactsJson { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public bool IsDeleted { get; set; }
        }

        private sealed class AgencyPersonnelRow
        {
            public string Id { get; set; } = string.Empty;
            public int AgencyDbId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public string Experience { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string CurrentShift { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? ImageUrl { get; set; }
        }

        private sealed class AgencyServiceRow
        {
            public string Id { get; set; } = string.Empty;
            public int AgencyDbId { get; set; }
            public string Category { get; set; } = string.Empty;
            public string Specialization { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string CoverageArea { get; set; } = string.Empty;
            public int ExperienceYears { get; set; }
            public string Certifications { get; set; } = string.Empty;
            public string Availability { get; set; } = string.Empty;
        }

        private sealed class AgencyDocRow
        {
            public string Id { get; set; } = string.Empty;
            public int AgencyDbId { get; set; }
            public string DocumentType { get; set; } = string.Empty;
            public string? FileUrl { get; set; }
            public string? UploadDate { get; set; }
            public string? ExpiryDate { get; set; }
            public string VerificationStatus { get; set; } = string.Empty;
            public string Remarks { get; set; } = string.Empty;
        }

        private sealed class AgencyPaRow
        {
            public string Id { get; set; } = string.Empty;
            public int AgencyDbId { get; set; }
            public string Organization { get; set; } = string.Empty;
            public string PropertyId { get; set; } = string.Empty;
            public string PropertyName { get; set; } = string.Empty;
            public string PropertyCode { get; set; } = string.Empty;
            public string PropertyType { get; set; } = string.Empty;
            public string PropertyAddress { get; set; } = string.Empty;
            public string City { get; set; } = string.Empty;
            public string State { get; set; } = string.Empty;
            public string AssignmentType { get; set; } = string.Empty;
            public string? AssignedBlocksJson { get; set; }
            public string AssignedFloorsZones { get; set; } = string.Empty;
            public string? AssignedFacilitiesAreasJson { get; set; }
            public string StartDate { get; set; } = string.Empty;
            public string EndDate { get; set; } = string.Empty;
            public string? RequestedServicesJson { get; set; }
            public string? ApprovedServicesJson { get; set; }
            public string? ApprovedBlocksJson { get; set; }
            public string PropertyContactPerson { get; set; } = string.Empty;
            public string PropertyContactNumber { get; set; } = string.Empty;
            public string PropertyManagerSponsor { get; set; } = string.Empty;
            public string? SupportingDocsJson { get; set; }
            public string Reason { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string? ReviewDate { get; set; }
            public string Reviewer { get; set; } = string.Empty;
            public string Comments { get; set; } = string.Empty;
            public string Restrictions { get; set; } = string.Empty;
        }

        private sealed class AgencyHistRow
        {
            public string Id { get; set; } = string.Empty;
            public int AgencyDbId { get; set; }
            public string Timestamp { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string Decision { get; set; } = string.Empty;
            public string Reviewer { get; set; } = string.Empty;
            public string Comments { get; set; } = string.Empty;
            public string? ChangesRequested { get; set; }
        }

        private sealed class MaintReqRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public string TicketNumber { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Priority { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string? ReportedDate { get; set; }
            public string PropertyId { get; set; } = string.Empty;
            public string PropertyName { get; set; } = string.Empty;
            public string? BlockId { get; set; }
            public string? BlockName { get; set; }
            public string? FloorId { get; set; }
            public string? FloorName { get; set; }
            public string? FlatNumber { get; set; }
            public string? LocationDescription { get; set; }
            public string? ReportedBy { get; set; }
            public string? AttachmentsJson { get; set; }
            public string? AssignedAgencyId { get; set; }
            public string? AssignedAgencyName { get; set; }
            public string? ScheduledDate { get; set; }
            public string? ScheduledTime { get; set; }
            public string? ResolutionNotes { get; set; }
            public string? CompletedDate { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public bool IsDeleted { get; set; }
        }

        private sealed class MaintPersRow
        {
            public string Id { get; set; } = string.Empty;
            public int RequestDbId { get; set; }
            public string PersonnelName { get; set; } = string.Empty;
        }

        private sealed class MaintFbRow
        {
            public string Id { get; set; } = string.Empty;
            public int RequestDbId { get; set; }
            public string MaintenanceRequestId { get; set; } = string.Empty;
            public string AdminName { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public string Timestamp { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        private sealed class SecDepRow
        {
            public string Id { get; set; } = string.Empty;
            public int DbId { get; set; }
            public string PropertyId { get; set; } = string.Empty;
            public string PropertyName { get; set; } = string.Empty;
            public string AgencyId { get; set; } = string.Empty;
            public string AgencyName { get; set; } = string.Empty;
            public string BlockName { get; set; } = string.Empty;
            public string Shift { get; set; } = string.Empty;
            public int RequiredGuards { get; set; }
            public int AllocatedGuards { get; set; }
            public string? StartDate { get; set; }
            public string? EndDate { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
            public bool IsDeleted { get; set; }
        }

        private sealed class SecPersRow
        {
            public string Id { get; set; } = string.Empty;
            public int DeploymentDbId { get; set; }
            public string GuardName { get; set; } = string.Empty;
            public string ShiftDate { get; set; } = string.Empty;
        }
    }
}

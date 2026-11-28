using System.Text.Json;
using beeproperties.admin.webapi.repository.Entities;

namespace beeproperties.admin.webapi.repository.Context
{
    internal static class EntityMapper
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static List<string> DeserializeStringList(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<string>();
            try
            {
                return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        public static string SerializeJson<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

        public static T? DeserializeJson<T>(string? json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch
            {
                return null;
            }
        }

        // ==========================================
        // PROPERTY MAPPINGS
        // ==========================================
        public static PropertyEntity ToEntity(this PropertyDbEntity db)
        {
            var blocks = db.Blocks.Where(b => !b.IsDeleted).Select(b =>
            {
                var floors = b.Floors.Where(f => !f.IsDeleted).OrderBy(f => f.FloorNumber).Select(f =>
                {
                    var flats = f.Flats.Where(fl => !fl.IsDeleted).Select(fl =>
                    {
                        var activeResident = fl.Residents.FirstOrDefault(r => r.IsActive);
                        return new PropertyFlatEntity
                        {
                            Id = fl.Id.ToString(),
                            Number = fl.FlatNumber,
                            Status = fl.Status,
                            BhkType = fl.BhkType,
                            CarpetAreaSqFt = fl.CarpetAreaSqFt,
                            ResidentType = activeResident?.ResidentType,
                            ResidentName = activeResident?.FullName,
                            Phone = activeResident?.Phone,
                            Email = activeResident?.Email
                        };
                    }).ToList();

                    var occ = flats.Count(fl => string.Equals(fl.Status, "Occupied", StringComparison.OrdinalIgnoreCase));
                    return new PropertyFloorEntity
                    {
                        Id = f.Id.ToString(),
                        FloorNumber = f.FloorNumber,
                        Name = f.Name,
                        TotalFlats = flats.Count,
                        OccupiedFlats = occ,
                        VacantFlats = flats.Count - occ,
                        Flats = flats
                    };
                }).ToList();

                var bTotal = floors.Sum(f => f.TotalFlats);
                var bOcc = floors.Sum(f => f.OccupiedFlats);
                return new PropertyBlockEntity
                {
                    Id = b.Id.ToString(),
                    Code = b.Code,
                    Name = b.Name,
                    Wing = b.Wing ?? string.Empty,
                    Elevators = b.Elevators,
                    PowerBackup = b.PowerBackup ?? string.Empty,
                    Security = b.Security ?? string.Empty,
                    Status = b.Status,
                    FloorsCount = floors.Count,
                    FlatsCount = bTotal,
                    OccupiedFlats = bOcc,
                    VacantFlats = bTotal - bOcc,
                    Floors = floors
                };
            }).ToList();

            var totalFlats = blocks.Sum(b => b.FlatsCount);
            var occupiedFlats = blocks.Sum(b => b.OccupiedFlats);

            PropertyRwaEntity? rwa = null;
            if (db.RwaAssociation != null)
            {
                rwa = new PropertyRwaEntity
                {
                    Status = db.RwaAssociation.Status,
                    Name = db.RwaAssociation.Name,
                    RegNumber = db.RwaAssociation.RegistrationNumber ?? string.Empty,
                    RegDate = db.RwaAssociation.RegistrationDate ?? string.Empty,
                    President = db.RwaAssociation.President ?? string.Empty,
                    Secretary = db.RwaAssociation.Secretary ?? string.Empty,
                    Treasurer = db.RwaAssociation.Treasurer ?? string.Empty,
                    ContactPhone = db.RwaAssociation.ContactPhone ?? string.Empty,
                    ContactEmail = db.RwaAssociation.ContactEmail ?? string.Empty,
                    OfficeHours = db.RwaAssociation.OfficeHours ?? string.Empty,
                    TotalMembers = db.RwaAssociation.Committee.Count + 3,
                    Committee = db.RwaAssociation.Committee.Select(c => new PropertyRwaMemberEntity
                    {
                        Id = c.Id.ToString(),
                        PropertyId = db.Id.ToString(),
                        Name = c.Name,
                        Role = c.Role,
                        Flat = c.Flat,
                        Phone = c.Phone,
                        Email = c.Email
                    }).ToList()
                };
            }

            return new PropertyEntity
            {
                Id = db.Id.ToString(),
                Code = db.Code,
                Name = db.Name,
                Tagline = db.Tagline ?? string.Empty,
                PropertyType = db.PropertyType,
                Status = db.PropertyStatus,
                Address = db.AddressLine1,
                Address2 = db.AddressLine2 ?? string.Empty,
                City = db.City,
                State = db.State,
                Zip = db.PinCode,
                Country = db.Country,
                MapLink = db.MapLink ?? string.Empty,
                Latitude = db.Latitude,
                Longitude = db.Longitude,
                Image = db.PrimaryImage ?? string.Empty,
                AdditionalImages = DeserializeStringList(db.AdditionalImages),
                BuiltYear = db.BuiltYear,
                RegistrationNumber = db.RegistrationNumber ?? string.Empty,
                LandArea = db.LandArea ?? string.Empty,
                Description = db.Description ?? string.Empty,
                PropertyManager = db.PropertyManager ?? string.Empty,
                PropertyManagerContact = db.PropertyManagerContact ?? string.Empty,
                EmergencyContact = db.EmergencyContact ?? string.Empty,
                InternalNotes = db.InternalNotes ?? string.Empty,
                Rating = (double)db.Rating,
                AccentColor = db.AccentColor ?? string.Empty,
                BadgeColor = db.BadgeColor ?? string.Empty,
                ArchitecturalStyle = db.ArchitecturalStyle ?? string.Empty,
                Features = DeserializeStringList(db.Features),
                TotalBlocks = blocks.Count,
                TotalFloors = blocks.Sum(b => b.FloorsCount),
                TotalFlats = totalFlats,
                OccupiedFlats = occupiedFlats,
                VacantFlats = totalFlats - occupiedFlats,
                RwaStatus = rwa?.Status ?? "Not Registered",
                Rwa = rwa,
                Blocks = blocks,
                Documents = db.Documents.Where(d => !d.IsDeleted).Select(d => new PropertyDocumentEntity
                {
                    Id = d.Id.ToString(),
                    PropertyId = db.Id.ToString(),
                    Name = d.DocumentName,
                    Category = d.Category,
                    FileUrl = d.FileUrl,
                    FileType = d.FileType,
                    FileSize = $"{Math.Max(1, d.FileSizeBytes / 1024)} KB",
                    Description = d.Description ?? string.Empty,
                    UploadDate = d.UploadDate.ToString("yyyy-MM-dd")
                }).ToList(),
                CreatedAt = db.CreatedAt,
                UpdatedAt = db.UpdatedAt,
                IsDeleted = db.IsDeleted
            };
        }

        public static BlockDbEntity ToDbEntity(this PropertyBlockEntity b)
        {
            var blockDb = new BlockDbEntity
            {
                Code = string.IsNullOrWhiteSpace(b.Code) ? b.Name : b.Code,
                Name = b.Name,
                Wing = b.Wing,
                Elevators = b.Elevators,
                PowerBackup = b.PowerBackup,
                Security = b.Security,
                Status = string.IsNullOrWhiteSpace(b.Status) ? "Operational" : b.Status,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var f in b.Floors)
            {
                var floorDb = new FloorDbEntity
                {
                    FloorNumber = f.FloorNumber,
                    Name = f.Name,
                    CreatedAt = DateTime.UtcNow
                };

                foreach (var fl in f.Flats)
                {
                    var flatDb = new FlatDbEntity
                    {
                        FlatNumber = fl.Number,
                        Status = string.IsNullOrWhiteSpace(fl.Status) ? "Vacant" : fl.Status,
                        BhkType = fl.BhkType,
                        CarpetAreaSqFt = fl.CarpetAreaSqFt,
                        CreatedAt = DateTime.UtcNow
                    };

                    if (!string.IsNullOrWhiteSpace(fl.ResidentName))
                    {
                        flatDb.Residents.Add(new ResidentDbEntity
                        {
                            ResidentType = string.IsNullOrWhiteSpace(fl.ResidentType) ? "Tenant" : fl.ResidentType,
                            FullName = fl.ResidentName,
                            Phone = fl.Phone ?? string.Empty,
                            Email = fl.Email,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        });
                    }

                    floorDb.Flats.Add(flatDb);
                }

                blockDb.Floors.Add(floorDb);
            }

            return blockDb;
        }

        // ==========================================
        // AGENCY MAPPINGS
        // ==========================================
        public static AgencyEntity ToEntity(this AgencyDbEntity db)
        {
            var personnel = db.Personnel.Where(p => !p.IsDeleted).Select(p => new AgencyPersonnelEntity
            {
                Id = p.Id.ToString(),
                Name = p.Name,
                Role = p.Role,
                Experience = p.Experience ?? string.Empty,
                Phone = p.Phone ?? string.Empty,
                Email = p.Email ?? string.Empty,
                Status = p.Status,
                CurrentShift = p.CurrentShift ?? "Unassigned"
            }).ToList();

            var allocated = personnel.Count(p => string.Equals(p.Status, "Assigned", StringComparison.OrdinalIgnoreCase));
            var onLeave = personnel.Count(p => string.Equals(p.Status, "On Leave", StringComparison.OrdinalIgnoreCase));
            var available = Math.Max(0, personnel.Count - allocated - onLeave);

            var propAssignments = db.PropertyAssignments.Select(pa => new AgencyPropertyAssignmentEntity
            {
                Id = pa.Id.ToString(),
                Organization = pa.Organization,
                PropertyId = pa.PropertyId.ToString(),
                PropertyName = pa.PropertyName,
                PropertyCode = pa.PropertyCode ?? string.Empty,
                PropertyType = pa.PropertyType ?? string.Empty,
                PropertyAddress = pa.PropertyAddress ?? string.Empty,
                City = pa.City ?? string.Empty,
                State = pa.State ?? string.Empty,
                AssignmentType = pa.AssignmentType,
                AssignedBlocks = DeserializeStringList(pa.AssignedBlocks),
                AssignedFloorsZones = pa.AssignedFloorsZones ?? string.Empty,
                AssignedFacilitiesAreas = DeserializeStringList(pa.AssignedFacilitiesAreas),
                StartDate = pa.StartDate,
                EndDate = pa.EndDate ?? string.Empty,
                RequestedServices = DeserializeStringList(pa.RequestedServices),
                ApprovedServices = DeserializeStringList(pa.ApprovedServices),
                ApprovedBlocks = DeserializeStringList(pa.ApprovedBlocks),
                PropertyContactPerson = pa.PropertyContactPerson ?? string.Empty,
                PropertyContactNumber = pa.PropertyContactNumber ?? string.Empty,
                PropertyManagerSponsor = pa.PropertyManagerSponsor ?? string.Empty,
                SupportingDocs = DeserializeStringList(pa.SupportingDocs),
                Reason = pa.Reason ?? string.Empty,
                Status = pa.Status,
                ReviewDate = pa.ReviewDate,
                Reviewer = pa.Reviewer ?? string.Empty,
                Comments = pa.Comments ?? string.Empty,
                Restrictions = pa.Restrictions ?? string.Empty
            }).ToList();

            var categories = DeserializeStringList(db.Categories);
            if (categories.Count == 0 && !string.IsNullOrWhiteSpace(db.PrimaryCategory))
            {
                categories.Add(db.PrimaryCategory);
            }

            return new AgencyEntity
            {
                Id = db.Id.ToString(),
                Name = db.Name,
                Category = db.PrimaryCategory,
                Categories = categories,
                LogoText = db.LogoText ?? string.Empty,
                ContactPerson = db.ContactPerson ?? string.Empty,
                Phone = db.Phone ?? string.Empty,
                Email = db.Email ?? string.Empty,
                AgreementStatus = db.AgreementStatus ?? string.Empty,
                AvailabilityStatus = db.AvailabilityStatus,
                TotalPersonnel = personnel.Count,
                AllocatedPersonnel = allocated,
                AvailablePersonnel = available,
                OnLeavePersonnel = onLeave,
                ActiveAssignmentsCount = propAssignments.Count(pa =>
                    pa.Status.StartsWith("Approved", StringComparison.OrdinalIgnoreCase)),
                RegistrationRefNumber = db.RegistrationRefNumber ?? db.AgencyCode ?? string.Empty,
                RegistrationStatus = db.RegistrationStatus,
                SubmissionDate = db.SubmissionDate?.ToString("yyyy-MM-dd") ?? db.CreatedAt.ToString("yyyy-MM-dd"),
                TermsAccepted = db.TermsAccepted,
                DeclarationAccepted = db.DeclarationAccepted,
                Agent = DeserializeJson<AgencyAgentEntity>(db.AgentDetails),
                Company = DeserializeJson<AgencyCompanyEntity>(db.CompanyDetails),
                Contacts = DeserializeJson<AgencyContactsEntity>(db.ContactDetails),
                Personnel = personnel,
                Services = db.Services.Select(s => new AgencyServiceEntity
                {
                    Id = s.Id.ToString(),
                    Category = s.Category,
                    Specialization = s.Specialization ?? string.Empty,
                    Description = s.Description ?? string.Empty,
                    CoverageArea = s.CoverageArea ?? string.Empty,
                    ExperienceYears = s.ExperienceYears,
                    Certifications = s.Certifications ?? string.Empty,
                    Availability = s.Availability ?? string.Empty
                }).ToList(),
                Documents = db.Documents.Where(d => !d.IsDeleted).Select(d => new AgencyDocumentEntity
                {
                    Id = d.Id.ToString(),
                    DocumentType = d.DocumentType,
                    FileName = d.FileName,
                    FileUrl = d.FileUrl,
                    UploadDate = d.UploadDate.ToString("yyyy-MM-dd"),
                    ExpiryDate = d.ExpiryDate?.ToString("yyyy-MM-dd"),
                    VerificationStatus = d.VerificationStatus,
                    Remarks = d.Remarks ?? string.Empty
                }).ToList(),
                PropertyAssignments = propAssignments,
                ApprovalHistory = db.ApprovalHistory.Select(h => new AgencyApprovalHistoryEntity
                {
                    Id = h.Id.ToString(),
                    Timestamp = h.Timestamp,
                    Type = h.Type,
                    Decision = h.Decision,
                    Reviewer = h.Reviewer,
                    Comments = h.Comments ?? string.Empty,
                    ChangesRequested = h.ChangesRequested
                }).ToList(),
                CreatedAt = db.CreatedAt,
                UpdatedAt = db.UpdatedAt,
                IsDeleted = db.IsDeleted
            };
        }
    }
}

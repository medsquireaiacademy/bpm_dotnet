using Microsoft.EntityFrameworkCore;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;

namespace beeproperties.admin.webapi.repository.Commands
{
    public class PropertyCommandRepository : IPropertyCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public PropertyCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<PropertyEntity> AddPropertyAsync(PropertyEntity property, CancellationToken cancellationToken = default)
        {
            var db = new PropertyDbEntity
            {
                Code = string.IsNullOrWhiteSpace(property.Code) ? $"PROP-{DateTime.UtcNow:yyyyMMdd}" : property.Code,
                Name = property.Name,
                Tagline = property.Tagline,
                PropertyType = property.PropertyType,
                PropertyStatus = property.Status,
                RegistrationNumber = property.RegistrationNumber,
                BuiltYear = property.BuiltYear,
                LandArea = property.LandArea,
                Description = property.Description,
                PrimaryImage = property.Image,
                AdditionalImages = EntityMapper.SerializeJson(property.AdditionalImages),
                AddressLine1 = property.Address,
                AddressLine2 = property.Address2,
                City = property.City,
                State = property.State,
                PinCode = property.Zip,
                Country = property.Country,
                MapLink = property.MapLink,
                Latitude = property.Latitude,
                Longitude = property.Longitude,
                PropertyManager = property.PropertyManager,
                PropertyManagerContact = property.PropertyManagerContact,
                EmergencyContact = property.EmergencyContact,
                InternalNotes = property.InternalNotes,
                Rating = (decimal)property.Rating,
                AccentColor = property.AccentColor,
                BadgeColor = property.BadgeColor,
                ArchitecturalStyle = property.ArchitecturalStyle,
                Features = EntityMapper.SerializeJson(property.Features),
                CreatedAt = DateTime.UtcNow
            };

            foreach (var b in property.Blocks)
            {
                db.Blocks.Add(b.ToDbEntity());
            }

            foreach (var d in property.Documents)
            {
                db.Documents.Add(new PropertyDocumentDbEntity
                {
                    DocumentName = d.Name,
                    Category = d.Category,
                    FileUrl = d.FileUrl,
                    FileType = string.IsNullOrWhiteSpace(d.FileType) ? "application/pdf" : d.FileType,
                    FileSizeBytes = 0,
                    Description = d.Description,
                    UploadDate = DateTime.TryParse(d.UploadDate, out var dt) ? dt : DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
            }

            _dbContext.Properties.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return db.ToEntity();
        }

        public async Task<PropertyEntity?> UpdatePropertyAsync(PropertyEntity property, CancellationToken cancellationToken = default)
        {
            var db = await FindPropertyDbAsync(property.Id, cancellationToken);
            if (db == null) return null;

            db.Code = property.Code;
            db.Name = property.Name;
            db.Tagline = property.Tagline;
            db.PropertyType = property.PropertyType;
            db.PropertyStatus = property.Status;
            db.RegistrationNumber = property.RegistrationNumber;
            db.BuiltYear = property.BuiltYear;
            db.LandArea = property.LandArea;
            db.Description = property.Description;
            db.PrimaryImage = property.Image;
            db.AdditionalImages = EntityMapper.SerializeJson(property.AdditionalImages);
            db.AddressLine1 = property.Address;
            db.AddressLine2 = property.Address2;
            db.City = property.City;
            db.State = property.State;
            db.PinCode = property.Zip;
            db.Country = property.Country;
            db.MapLink = property.MapLink;
            db.Latitude = property.Latitude;
            db.Longitude = property.Longitude;
            db.PropertyManager = property.PropertyManager;
            db.PropertyManagerContact = property.PropertyManagerContact;
            db.EmergencyContact = property.EmergencyContact;
            db.InternalNotes = property.InternalNotes;
            db.Rating = (decimal)property.Rating;
            db.AccentColor = property.AccentColor;
            db.BadgeColor = property.BadgeColor;
            db.ArchitecturalStyle = property.ArchitecturalStyle;
            db.Features = EntityMapper.SerializeJson(property.Features);
            db.UpdatedAt = DateTime.UtcNow;

            // Synchronize Blocks -> Floors -> Flats -> Residents
            var existingBlocks = db.Blocks.Where(b => !b.IsDeleted).ToList();
            var incomingBlockIds = property.Blocks
                .Select(b => int.TryParse(b.Id, out var bid) ? bid : 0)
                .Where(bid => bid > 0)
                .ToHashSet();

            foreach (var eb in existingBlocks)
            {
                if (!incomingBlockIds.Contains(eb.Id))
                {
                    eb.IsDeleted = true;
                    eb.UpdatedAt = DateTime.UtcNow;
                }
            }

            foreach (var b in property.Blocks)
            {
                if (int.TryParse(b.Id, out var bid) && existingBlocks.FirstOrDefault(x => x.Id == bid) is { } matchBlock)
                {
                    matchBlock.Name = b.Name;
                    matchBlock.Wing = b.Wing;
                    matchBlock.Elevators = b.Elevators;
                    matchBlock.PowerBackup = b.PowerBackup;
                    matchBlock.Security = b.Security;
                    matchBlock.Status = b.Status;
                    matchBlock.UpdatedAt = DateTime.UtcNow;

                    SyncFloors(matchBlock, b.Floors);
                }
                else
                {
                    db.Blocks.Add(b.ToDbEntity());
                }
            }

            // Synchronize Documents
            var existingDocs = db.Documents.Where(d => !d.IsDeleted).ToList();
            var incomingDocIds = property.Documents
                .Select(d => int.TryParse(d.Id, out var did) ? did : 0)
                .Where(did => did > 0)
                .ToHashSet();

            foreach (var ed in existingDocs)
            {
                if (!incomingDocIds.Contains(ed.Id))
                {
                    ed.IsDeleted = true;
                    ed.UpdatedAt = DateTime.UtcNow;
                }
            }

            foreach (var d in property.Documents)
            {
                if (!int.TryParse(d.Id, out var did) || existingDocs.All(x => x.Id != did))
                {
                    db.Documents.Add(new PropertyDocumentDbEntity
                    {
                        DocumentName = d.Name,
                        Category = d.Category,
                        FileUrl = d.FileUrl,
                        FileType = string.IsNullOrWhiteSpace(d.FileType) ? "application/pdf" : d.FileType,
                        Description = d.Description,
                        UploadDate = DateTime.TryParse(d.UploadDate, out var dt) ? dt : DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Synchronize RWA Association
            if (property.Rwa != null)
            {
                if (db.RwaAssociation == null)
                {
                    db.RwaAssociation = new RwaAssociationDbEntity
                    {
                        CreatedAt = DateTime.UtcNow
                    };
                }

                db.RwaAssociation.Status = property.Rwa.Status;
                db.RwaAssociation.Name = property.Rwa.Name;
                db.RwaAssociation.RegistrationNumber = property.Rwa.RegNumber;
                db.RwaAssociation.RegistrationDate = property.Rwa.RegDate;
                db.RwaAssociation.President = property.Rwa.President;
                db.RwaAssociation.Secretary = property.Rwa.Secretary;
                db.RwaAssociation.Treasurer = property.Rwa.Treasurer;
                db.RwaAssociation.ContactPhone = property.Rwa.ContactPhone;
                db.RwaAssociation.ContactEmail = property.Rwa.ContactEmail;
                db.RwaAssociation.OfficeHours = property.Rwa.OfficeHours;
                db.RwaAssociation.UpdatedAt = DateTime.UtcNow;

                var existingCommittee = db.RwaAssociation.Committee.ToList();
                var incomingMemberIds = property.Rwa.Committee
                    .Select(c => int.TryParse(c.Id, out var cid) ? cid : 0)
                    .Where(cid => cid > 0)
                    .ToHashSet();

                foreach (var ec in existingCommittee)
                {
                    if (!incomingMemberIds.Contains(ec.Id))
                    {
                        _dbContext.RwaCommitteeMembers.Remove(ec);
                    }
                }

                foreach (var c in property.Rwa.Committee)
                {
                    if (!int.TryParse(c.Id, out var cid) || existingCommittee.All(x => x.Id != cid))
                    {
                        db.RwaAssociation.Committee.Add(new RwaCommitteeMemberDbEntity
                        {
                            Name = c.Name,
                            Role = c.Role,
                            Flat = c.Flat,
                            Phone = c.Phone,
                            Email = c.Email,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return db.ToEntity();
        }

        private static void SyncFloors(BlockDbEntity blockDb, List<PropertyFloorEntity> incomingFloors)
        {
            var existingFloors = blockDb.Floors.Where(f => !f.IsDeleted).ToList();
            var incomingFloorIds = incomingFloors
                .Select(f => int.TryParse(f.Id, out var fid) ? fid : 0)
                .Where(fid => fid > 0)
                .ToHashSet();

            foreach (var ef in existingFloors)
            {
                if (!incomingFloorIds.Contains(ef.Id))
                {
                    ef.IsDeleted = true;
                    ef.UpdatedAt = DateTime.UtcNow;
                }
            }

            foreach (var f in incomingFloors)
            {
                if (int.TryParse(f.Id, out var fid) && existingFloors.FirstOrDefault(x => x.Id == fid) is { } matchFloor)
                {
                    matchFloor.FloorNumber = f.FloorNumber;
                    matchFloor.Name = f.Name;
                    matchFloor.UpdatedAt = DateTime.UtcNow;

                    SyncFlats(matchFloor, f.Flats);
                }
                else
                {
                    var floorDb = new FloorDbEntity
                    {
                        FloorNumber = f.FloorNumber,
                        Name = f.Name,
                        CreatedAt = DateTime.UtcNow
                    };
                    foreach (var fl in f.Flats)
                    {
                        floorDb.Flats.Add(new FlatDbEntity
                        {
                            FlatNumber = fl.Number,
                            Status = string.IsNullOrWhiteSpace(fl.Status) ? "Vacant" : fl.Status,
                            BhkType = fl.BhkType,
                            CarpetAreaSqFt = fl.CarpetAreaSqFt,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                    blockDb.Floors.Add(floorDb);
                }
            }
        }

        private static void SyncFlats(FloorDbEntity floorDb, List<PropertyFlatEntity> incomingFlats)
        {
            var existingFlats = floorDb.Flats.Where(fl => !fl.IsDeleted).ToList();
            var incomingFlatNumbers = incomingFlats.Select(fl => fl.Number).ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var efl in existingFlats)
            {
                if (!incomingFlatNumbers.Contains(efl.FlatNumber))
                {
                    efl.IsDeleted = true;
                    efl.UpdatedAt = DateTime.UtcNow;
                }
            }

            foreach (var fl in incomingFlats)
            {
                var matchFlat = existingFlats.FirstOrDefault(x => string.Equals(x.FlatNumber, fl.Number, StringComparison.OrdinalIgnoreCase));
                if (matchFlat != null)
                {
                    matchFlat.Status = fl.Status;
                    matchFlat.BhkType = fl.BhkType;
                    matchFlat.CarpetAreaSqFt = fl.CarpetAreaSqFt;
                    matchFlat.UpdatedAt = DateTime.UtcNow;

                    var activeResident = matchFlat.Residents.FirstOrDefault(r => r.IsActive);
                    if (!string.IsNullOrWhiteSpace(fl.ResidentName))
                    {
                        if (activeResident != null)
                        {
                            activeResident.FullName = fl.ResidentName;
                            activeResident.ResidentType = fl.ResidentType ?? activeResident.ResidentType;
                            activeResident.Phone = fl.Phone ?? activeResident.Phone;
                            activeResident.Email = fl.Email;
                        }
                        else
                        {
                            matchFlat.Residents.Add(new ResidentDbEntity
                            {
                                FullName = fl.ResidentName,
                                ResidentType = fl.ResidentType ?? "Tenant",
                                Phone = fl.Phone ?? string.Empty,
                                Email = fl.Email,
                                IsActive = true,
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                    }
                    else if (activeResident != null && string.Equals(fl.Status, "Vacant", StringComparison.OrdinalIgnoreCase))
                    {
                        activeResident.IsActive = false;
                    }
                }
                else
                {
                    var newFlatDb = new FlatDbEntity
                    {
                        FlatNumber = fl.Number,
                        Status = string.IsNullOrWhiteSpace(fl.Status) ? "Vacant" : fl.Status,
                        BhkType = fl.BhkType,
                        CarpetAreaSqFt = fl.CarpetAreaSqFt,
                        CreatedAt = DateTime.UtcNow
                    };
                    if (!string.IsNullOrWhiteSpace(fl.ResidentName))
                    {
                        newFlatDb.Residents.Add(new ResidentDbEntity
                        {
                            FullName = fl.ResidentName,
                            ResidentType = fl.ResidentType ?? "Tenant",
                            Phone = fl.Phone ?? string.Empty,
                            Email = fl.Email,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                    floorDb.Flats.Add(newFlatDb);
                }
            }
        }

        public async Task<bool> DeletePropertyAsync(string id, CancellationToken cancellationToken = default)
        {
            var db = await FindPropertyDbAsync(id, cancellationToken);
            if (db == null) return false;

            db.IsDeleted = true;
            db.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task<PropertyDbEntity?> FindPropertyDbAsync(string id, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var query = _dbContext.Properties
                .Include(p => p.Blocks)
                    .ThenInclude(b => b.Floors)
                        .ThenInclude(f => f.Flats)
                            .ThenInclude(fl => fl.Residents)
                .Include(p => p.Documents)
                .Include(p => p.RwaAssociation)
                    .ThenInclude(r => r!.Committee)
                .Where(p => !p.IsDeleted);

            if (int.TryParse(id, out var numId))
            {
                return await query.FirstOrDefaultAsync(p => p.Id == numId, cancellationToken);
            }

            return await query.FirstOrDefaultAsync(
                p => p.Code == id || p.Guid.ToString() == id,
                cancellationToken);
        }
    }

    public class MaintenanceCommandRepository : IMaintenanceCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public MaintenanceCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<MaintenanceRequestEntity> AddRequestAsync(MaintenanceRequestEntity request, CancellationToken cancellationToken = default)
        {
            var propId = await ResolvePropertyIdAsync(request.ApartmentId, cancellationToken);
            int? blockId = int.TryParse(request.BlockId, out var bid) ? bid : null;
            int? floorId = int.TryParse(request.FloorId, out var fid) ? fid : null;
            int? agencyId = int.TryParse(request.AssignedAgencyId, out var aid) ? aid : null;

            var db = new MaintenanceRequestDbEntity
            {
                TicketNumber = string.IsNullOrWhiteSpace(request.TicketNumber) ? $"MNT-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100, 999)}" : request.TicketNumber,
                PropertyId = propId,
                BlockId = blockId,
                FloorId = floorId,
                FlatNumber = request.FlatNumber,
                LocationDescription = request.LocationDescription,
                Title = request.Title,
                Description = request.Description,
                Category = request.Category,
                Priority = request.Priority,
                Status = request.Status,
                AssignedAgencyId = agencyId,
                ReportedDate = DateTime.TryParse(request.ReportedDate, out var repDt) ? repDt : DateTime.UtcNow,
                ScheduledDate = DateTime.TryParse(request.ScheduledDate, out var schDt) ? schDt : null,
                ScheduledTimeSlot = request.ScheduledTime,
                ResolutionNotes = request.ResolutionNotes,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var pName in request.AssignedPersonnel)
            {
                db.AssignedPersonnel.Add(new MaintenanceAssignedPersonnelDbEntity
                {
                    PersonnelName = pName,
                    AssignedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    CreatedAt = DateTime.UtcNow
                });
            }

            _dbContext.MaintenanceRequests.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);
            request.Id = db.Id.ToString();
            request.TicketNumber = db.TicketNumber;
            return request;
        }

        public async Task<MaintenanceRequestEntity?> UpdateRequestAsync(MaintenanceRequestEntity request, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(request.Id, out var numId)) return null;

            var db = await _dbContext.MaintenanceRequests
                .Include(m => m.AssignedPersonnel)
                .Include(m => m.Feedback)
                .FirstOrDefaultAsync(m => !m.IsDeleted && m.Id == numId, cancellationToken);

            if (db == null) return null;

            db.Title = request.Title;
            db.Description = request.Description;
            db.Category = request.Category;
            db.Priority = request.Priority;
            db.Status = request.Status;
            db.AssignedAgencyId = int.TryParse(request.AssignedAgencyId, out var aid) ? aid : db.AssignedAgencyId;
            db.ScheduledDate = DateTime.TryParse(request.ScheduledDate, out var schDt) ? schDt : db.ScheduledDate;
            db.ScheduledTimeSlot = request.ScheduledTime ?? db.ScheduledTimeSlot;
            db.ResolutionNotes = request.ResolutionNotes;
            db.CompletedDate = DateTime.TryParse(request.CompletedDate, out var compDt) ? compDt : db.CompletedDate;
            db.UpdatedAt = DateTime.UtcNow;

            // Sync AssignedPersonnel
            var existingNames = db.AssignedPersonnel.Select(p => p.PersonnelName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var name in request.AssignedPersonnel)
            {
                if (!existingNames.Contains(name))
                {
                    db.AssignedPersonnel.Add(new MaintenanceAssignedPersonnelDbEntity
                    {
                        PersonnelName = name,
                        AssignedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Sync Feedback
            var existingFbIds = db.Feedback.Select(f => f.Id).ToHashSet();
            foreach (var fb in request.AdminFeedback)
            {
                if (!int.TryParse(fb.Id, out var fbid) || !existingFbIds.Contains(fbid))
                {
                    db.Feedback.Add(new MaintenanceFeedbackDbEntity
                    {
                        AdminName = fb.AdminName,
                        Message = fb.Message,
                        Timestamp = fb.Timestamp,
                        Status = fb.Status,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return request;
        }

        public async Task<bool> DeleteRequestAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return false;
            var db = await _dbContext.MaintenanceRequests.FirstOrDefaultAsync(m => !m.IsDeleted && m.Id == numId, cancellationToken);
            if (db == null) return false;

            db.IsDeleted = true;
            db.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task<int> ResolvePropertyIdAsync(string propertyId, CancellationToken cancellationToken)
        {
            if (int.TryParse(propertyId, out var pid)) return pid;
            var prop = await _dbContext.Properties.AsNoTracking().FirstOrDefaultAsync(p => p.Code == propertyId, cancellationToken);
            return prop?.Id ?? 0;
        }
    }

    public class SecurityCommandRepository : ISecurityCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public SecurityCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<SecurityDeploymentEntity> AddDeploymentAsync(SecurityDeploymentEntity deployment, CancellationToken cancellationToken = default)
        {
            _ = int.TryParse(deployment.ApartmentId, out var propId);
            _ = int.TryParse(deployment.AgencyId, out var agId);

            var db = new SecurityDeploymentDbEntity
            {
                PropertyId = propId,
                AgencyId = agId,
                ZoneName = deployment.BlockName,
                Shift = deployment.Shift,
                RequiredGuards = deployment.RequiredGuards,
                AllocatedGuards = deployment.AllocatedGuards,
                StartDate = DateTime.TryParse(deployment.StartDate, out var sDt) ? sDt : DateTime.UtcNow,
                EndDate = DateTime.TryParse(deployment.EndDate, out var eDt) ? eDt : null,
                Status = string.IsNullOrWhiteSpace(deployment.Status) ? "Active" : deployment.Status,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var guard in deployment.PersonnelNames)
            {
                db.Personnel.Add(new SecurityDeploymentPersonnelDbEntity
                {
                    GuardName = guard,
                    ShiftDate = deployment.StartDate,
                    CreatedAt = DateTime.UtcNow
                });
            }

            _dbContext.SecurityDeployments.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);
            deployment.Id = db.Id.ToString();
            return deployment;
        }

        public async Task<SecurityDeploymentEntity?> UpdateDeploymentAsync(SecurityDeploymentEntity deployment, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(deployment.Id, out var numId)) return null;
            var db = await _dbContext.SecurityDeployments.FirstOrDefaultAsync(d => !d.IsDeleted && d.Id == numId, cancellationToken);
            if (db == null) return null;

            db.Status = deployment.Status;
            db.ZoneName = deployment.BlockName;
            db.Shift = deployment.Shift;
            db.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            return deployment;
        }

        public async Task<bool> DeleteDeploymentAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return false;
            var db = await _dbContext.SecurityDeployments.FirstOrDefaultAsync(d => !d.IsDeleted && d.Id == numId, cancellationToken);
            if (db == null) return false;

            db.IsDeleted = true;
            db.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    public class SettingsCommandRepository : ISettingsCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public SettingsCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ServiceCategoryEntity> AddCategoryAsync(ServiceCategoryEntity category, CancellationToken cancellationToken = default)
        {
            var db = new ServiceCategoryDbEntity
            {
                Name = category.Name,
                Description = category.Description,
                Status = string.IsNullOrWhiteSpace(category.Status) ? "Active" : category.Status,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.ServiceCategories.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);
            category.Id = db.Id.ToString();
            category.CreatedAt = db.CreatedAt;
            return category;
        }

        public async Task<ServiceCategoryEntity?> UpdateCategoryAsync(ServiceCategoryEntity category, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(category.Id, out var numId)) return null;
            var db = await _dbContext.ServiceCategories.FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == numId, cancellationToken);
            if (db == null) return null;

            db.Name = category.Name;
            db.Description = category.Description;
            db.Status = category.Status;
            db.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            category.UpdatedAt = db.UpdatedAt;
            return category;
        }

        public async Task<bool> DeleteCategoryAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return false;
            var db = await _dbContext.ServiceCategories.FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == numId, cancellationToken);
            if (db == null) return false;

            db.IsDeleted = true;
            db.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task SetLookupValuesAsync(string group, List<string> values, CancellationToken cancellationToken = default)
        {
            var existing = await _dbContext.MasterLookups
                .Where(l => !l.IsDeleted && l.LookupGroup == group)
                .ToListAsync(cancellationToken);

            foreach (var item in existing)
            {
                item.IsDeleted = true;
                item.UpdatedAt = DateTime.UtcNow;
            }

            int order = 0;
            foreach (var val in values)
            {
                _dbContext.MasterLookups.Add(new MasterLookupDbEntity
                {
                    LookupGroup = group,
                    LookupValue = val,
                    DisplayOrder = order++,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<AppPreferencesEntity> UpdatePreferencesAsync(AppPreferencesEntity preferences, CancellationToken cancellationToken = default)
        {
            var db = await _dbContext.AppPreferences.FirstOrDefaultAsync(p => !p.IsDeleted, cancellationToken);
            if (db == null)
            {
                db = new AppPreferencesDbEntity
                {
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.AppPreferences.Add(db);
            }

            db.Theme = preferences.Theme;
            db.PreferencesJson = preferences.PreferencesJson;
            db.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            preferences.Id = db.Id.ToString();
            return preferences;
        }

        public Task ResetDataAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    public class AuthCommandRepository : IAuthCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public AuthCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<AdminUserEntity> UpdateUserAsync(AdminUserEntity user, CancellationToken cancellationToken = default)
        {
            UserDbEntity? db = null;
            if (int.TryParse(user.Id, out var numId))
            {
                db = await _dbContext.Users.FirstOrDefaultAsync(u => !u.IsDeleted && u.Id == numId, cancellationToken);
            }
            if (db == null && !string.IsNullOrWhiteSpace(user.Username))
            {
                db = await _dbContext.Users.FirstOrDefaultAsync(u => !u.IsDeleted && u.Username == user.Username, cancellationToken);
            }

            if (db != null)
            {
                db.Email = user.Email;
                db.FullName = user.FullName;
                db.Initials = user.Initials;
                db.Phone = user.Phone;
                db.Title = user.Title;
                db.PasswordHash = user.PasswordHash;
                db.LastLoginAt = user.LastLoginAt;
                db.UpdatedAt = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return user;
        }

        public async Task AddActivityAsync(ActivityEntity activity, CancellationToken cancellationToken = default)
        {
            var db = new ActivityDbEntity
            {
                ActivityType = activity.ActivityType,
                Title = activity.Title,
                Description = activity.Description,
                Icon = activity.Icon,
                EntityId = activity.EntityId,
                Timestamp = activity.Timestamp == default ? DateTime.UtcNow : activity.Timestamp,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Activities.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);
            activity.Id = db.Id.ToString();
        }
    }
}

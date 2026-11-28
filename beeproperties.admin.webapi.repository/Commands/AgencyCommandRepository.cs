using Microsoft.EntityFrameworkCore;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;

namespace beeproperties.admin.webapi.repository.Commands
{
    public class AgencyCommandRepository : IAgencyCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public AgencyCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<AgencyEntity> AddAsync(AgencyEntity entity, CancellationToken cancellationToken = default)
        {
            var db = new AgencyDbEntity
            {
                AgencyCode = entity.RegistrationRefNumber,
                Name = entity.Name,
                PrimaryCategory = entity.Category,
                Categories = EntityMapper.SerializeJson(entity.Categories),
                LogoText = entity.LogoText,
                ContactPerson = entity.ContactPerson,
                Phone = entity.Phone,
                Email = entity.Email,
                AgreementStatus = entity.AgreementStatus,
                AvailabilityStatus = string.IsNullOrWhiteSpace(entity.AvailabilityStatus) ? "Available" : entity.AvailabilityStatus,
                RegistrationRefNumber = entity.RegistrationRefNumber,
                RegistrationStatus = string.IsNullOrWhiteSpace(entity.RegistrationStatus) ? "Submitted" : entity.RegistrationStatus,
                SubmissionDate = DateTime.TryParse(entity.SubmissionDate, out var subDt) ? subDt : DateTime.UtcNow,
                TermsAccepted = entity.TermsAccepted,
                DeclarationAccepted = entity.DeclarationAccepted,
                AgentDetails = entity.Agent != null ? EntityMapper.SerializeJson(entity.Agent) : null,
                CompanyDetails = entity.Company != null ? EntityMapper.SerializeJson(entity.Company) : null,
                ContactDetails = entity.Contacts != null ? EntityMapper.SerializeJson(entity.Contacts) : null,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var p in entity.Personnel)
            {
                db.Personnel.Add(new AgencyPersonnelDbEntity
                {
                    Name = p.Name,
                    Role = p.Role,
                    Experience = p.Experience,
                    Phone = p.Phone,
                    Email = p.Email,
                    Status = string.IsNullOrWhiteSpace(p.Status) ? "Available" : p.Status,
                    CurrentShift = p.CurrentShift,
                    CreatedAt = DateTime.UtcNow
                });
            }

            foreach (var s in entity.Services)
            {
                db.Services.Add(new AgencyServiceDbEntity
                {
                    Category = s.Category,
                    Specialization = s.Specialization,
                    Description = s.Description,
                    CoverageArea = s.CoverageArea,
                    ExperienceYears = s.ExperienceYears,
                    Certifications = s.Certifications,
                    Availability = s.Availability,
                    CreatedAt = DateTime.UtcNow
                });
            }

            foreach (var d in entity.Documents)
            {
                db.Documents.Add(new AgencyDocumentDbEntity
                {
                    DocumentType = d.DocumentType,
                    FileName = d.FileName,
                    FileUrl = d.FileUrl,
                    UploadDate = DateTime.TryParse(d.UploadDate, out var upDt) ? upDt : DateTime.UtcNow,
                    ExpiryDate = DateTime.TryParse(d.ExpiryDate, out var expDt) ? expDt : null,
                    VerificationStatus = string.IsNullOrWhiteSpace(d.VerificationStatus) ? "Verified" : d.VerificationStatus,
                    Remarks = d.Remarks,
                    CreatedAt = DateTime.UtcNow
                });
            }

            foreach (var h in entity.ApprovalHistory)
            {
                db.ApprovalHistory.Add(new AgencyApprovalHistoryDbEntity
                {
                    Timestamp = h.Timestamp,
                    Type = h.Type,
                    Decision = h.Decision,
                    Reviewer = h.Reviewer,
                    Comments = h.Comments,
                    ChangesRequested = h.ChangesRequested != null ? EntityMapper.SerializeJson(h.ChangesRequested) : null,
                    CreatedAt = DateTime.UtcNow
                });
            }

            _dbContext.Agencies.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return db.ToEntity();
        }

        public async Task<AgencyEntity?> UpdateAsync(AgencyEntity entity, CancellationToken cancellationToken = default)
        {
            var db = await FindAgencyDbAsync(entity.Id, cancellationToken);
            if (db == null) return null;

            db.Name = entity.Name;
            db.PrimaryCategory = entity.Category;
            db.Categories = EntityMapper.SerializeJson(entity.Categories);
            db.LogoText = entity.LogoText;
            db.ContactPerson = entity.ContactPerson;
            db.Phone = entity.Phone;
            db.Email = entity.Email;
            db.AgreementStatus = entity.AgreementStatus;
            db.AvailabilityStatus = entity.AvailabilityStatus;
            db.RegistrationRefNumber = entity.RegistrationRefNumber;
            db.RegistrationStatus = entity.RegistrationStatus;
            db.TermsAccepted = entity.TermsAccepted;
            db.DeclarationAccepted = entity.DeclarationAccepted;
            if (entity.Agent != null) db.AgentDetails = EntityMapper.SerializeJson(entity.Agent);
            if (entity.Company != null) db.CompanyDetails = EntityMapper.SerializeJson(entity.Company);
            if (entity.Contacts != null) db.ContactDetails = EntityMapper.SerializeJson(entity.Contacts);
            db.UpdatedAt = DateTime.UtcNow;

            // Synchronize Personnel
            var existingPersonnel = db.Personnel.Where(p => !p.IsDeleted).ToList();
            var incomingPersonnelIds = entity.Personnel
                .Select(p => int.TryParse(p.Id, out var pid) ? pid : 0)
                .Where(pid => pid > 0)
                .ToHashSet();

            foreach (var existingP in existingPersonnel)
            {
                if (!incomingPersonnelIds.Contains(existingP.Id))
                {
                    existingP.IsDeleted = true;
                    existingP.UpdatedAt = DateTime.UtcNow;
                }
            }

            foreach (var p in entity.Personnel)
            {
                if (int.TryParse(p.Id, out var pid) && existingPersonnel.FirstOrDefault(x => x.Id == pid) is { } matchP)
                {
                    matchP.Name = p.Name;
                    matchP.Role = p.Role;
                    matchP.Experience = p.Experience;
                    matchP.Phone = p.Phone;
                    matchP.Email = p.Email;
                    matchP.Status = p.Status;
                    matchP.CurrentShift = p.CurrentShift;
                    matchP.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    db.Personnel.Add(new AgencyPersonnelDbEntity
                    {
                        Name = p.Name,
                        Role = p.Role,
                        Experience = p.Experience,
                        Phone = p.Phone,
                        Email = p.Email,
                        Status = string.IsNullOrWhiteSpace(p.Status) ? "Available" : p.Status,
                        CurrentShift = p.CurrentShift,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Synchronize Services
            db.Services.Clear();
            foreach (var s in entity.Services)
            {
                db.Services.Add(new AgencyServiceDbEntity
                {
                    Category = s.Category,
                    Specialization = s.Specialization,
                    Description = s.Description,
                    CoverageArea = s.CoverageArea,
                    ExperienceYears = s.ExperienceYears,
                    Certifications = s.Certifications,
                    Availability = s.Availability,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // Synchronize Documents
            var existingDocs = db.Documents.Where(d => !d.IsDeleted).ToList();
            var incomingDocIds = entity.Documents
                .Select(d => int.TryParse(d.Id, out var did) ? did : 0)
                .Where(did => did > 0)
                .ToHashSet();

            foreach (var existingD in existingDocs)
            {
                if (!incomingDocIds.Contains(existingD.Id))
                {
                    existingD.IsDeleted = true;
                }
            }

            foreach (var d in entity.Documents)
            {
                if (!int.TryParse(d.Id, out var did) || existingDocs.All(x => x.Id != did))
                {
                    db.Documents.Add(new AgencyDocumentDbEntity
                    {
                        DocumentType = d.DocumentType,
                        FileName = d.FileName,
                        FileUrl = d.FileUrl,
                        UploadDate = DateTime.TryParse(d.UploadDate, out var upDt) ? upDt : DateTime.UtcNow,
                        ExpiryDate = DateTime.TryParse(d.ExpiryDate, out var expDt) ? expDt : null,
                        VerificationStatus = string.IsNullOrWhiteSpace(d.VerificationStatus) ? "Verified" : d.VerificationStatus,
                        Remarks = d.Remarks,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Synchronize PropertyAssignments
            var existingPas = db.PropertyAssignments.ToList();
            foreach (var pa in entity.PropertyAssignments)
            {
                if (int.TryParse(pa.Id, out var paid) && existingPas.FirstOrDefault(x => x.Id == paid) is { } matchPa)
                {
                    matchPa.Status = pa.Status;
                    matchPa.ReviewDate = pa.ReviewDate;
                    matchPa.Reviewer = pa.Reviewer;
                    matchPa.Comments = pa.Comments;
                    matchPa.Restrictions = pa.Restrictions;
                    matchPa.ApprovedServices = EntityMapper.SerializeJson(pa.ApprovedServices);
                    matchPa.ApprovedBlocks = EntityMapper.SerializeJson(pa.ApprovedBlocks);
                    matchPa.StartDate = pa.StartDate;
                    matchPa.EndDate = pa.EndDate;
                }
                else
                {
                    _ = int.TryParse(pa.PropertyId, out var propId);
                    db.PropertyAssignments.Add(new AgencyPropertyAssignmentDbEntity
                    {
                        Organization = pa.Organization,
                        PropertyId = propId,
                        PropertyName = pa.PropertyName,
                        PropertyCode = pa.PropertyCode,
                        PropertyType = pa.PropertyType,
                        PropertyAddress = pa.PropertyAddress,
                        City = pa.City,
                        State = pa.State,
                        AssignmentType = pa.AssignmentType,
                        AssignedBlocks = EntityMapper.SerializeJson(pa.AssignedBlocks),
                        AssignedFloorsZones = pa.AssignedFloorsZones,
                        AssignedFacilitiesAreas = EntityMapper.SerializeJson(pa.AssignedFacilitiesAreas),
                        StartDate = pa.StartDate,
                        EndDate = pa.EndDate,
                        RequestedServices = EntityMapper.SerializeJson(pa.RequestedServices),
                        ApprovedServices = EntityMapper.SerializeJson(pa.ApprovedServices),
                        ApprovedBlocks = EntityMapper.SerializeJson(pa.ApprovedBlocks),
                        PropertyContactPerson = pa.PropertyContactPerson,
                        PropertyContactNumber = pa.PropertyContactNumber,
                        PropertyManagerSponsor = pa.PropertyManagerSponsor,
                        SupportingDocs = EntityMapper.SerializeJson(pa.SupportingDocs),
                        Reason = pa.Reason,
                        Status = pa.Status,
                        ReviewDate = pa.ReviewDate,
                        Reviewer = pa.Reviewer,
                        Comments = pa.Comments,
                        Restrictions = pa.Restrictions,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            // Synchronize ApprovalHistory
            var existingHistIds = db.ApprovalHistory.Select(h => h.Id).ToHashSet();
            foreach (var h in entity.ApprovalHistory)
            {
                if (!int.TryParse(h.Id, out var hid) || !existingHistIds.Contains(hid))
                {
                    db.ApprovalHistory.Add(new AgencyApprovalHistoryDbEntity
                    {
                        Timestamp = h.Timestamp,
                        Type = h.Type,
                        Decision = h.Decision,
                        Reviewer = h.Reviewer,
                        Comments = h.Comments,
                        ChangesRequested = h.ChangesRequested != null ? EntityMapper.SerializeJson(h.ChangesRequested) : null,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return db.ToEntity();
        }

        public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        {
            var db = await FindAgencyDbAsync(id, cancellationToken);
            if (db == null) return false;

            db.IsDeleted = true;
            db.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task<AgencyDbEntity?> FindAgencyDbAsync(string id, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var query = _dbContext.Agencies
                .Include(a => a.Personnel)
                .Include(a => a.Services)
                .Include(a => a.Documents)
                .Include(a => a.PropertyAssignments)
                .Include(a => a.ApprovalHistory)
                .Where(a => !a.IsDeleted);

            if (int.TryParse(id, out var numId))
            {
                return await query.FirstOrDefaultAsync(a => a.Id == numId, cancellationToken);
            }

            return await query.FirstOrDefaultAsync(
                a => a.AgencyCode == id || a.RegistrationRefNumber == id || a.Guid.ToString() == id,
                cancellationToken);
        }
    }
}

using beeproperties.admin.webapi.models.DTO.Response;
using beeproperties.admin.webapi.models.Models.Commands;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Query.Interface;
using beeproperties.admin.webapi.services.Commands.Interface;

namespace beeproperties.admin.webapi.services.Commands
{
    public class MaintenanceCommandService : IMaintenanceCommandService
    {
        private readonly IMaintenanceCommandRepository _commandRepository;
        private readonly IMaintenanceQueryRepository _queryRepository;
        private readonly IAgencyQueryRepository _agencyQueryRepository;

        public MaintenanceCommandService(
            IMaintenanceCommandRepository commandRepository,
            IMaintenanceQueryRepository queryRepository,
            IAgencyQueryRepository agencyQueryRepository)
        {
            _commandRepository = commandRepository;
            _queryRepository = queryRepository;
            _agencyQueryRepository = agencyQueryRepository;
        }

        public async Task<MaintenanceTicketDetailDto> CreateTicketAsync(CreateMaintenanceTicketCommand command, CancellationToken cancellationToken = default)
        {
            var existingTickets = await _queryRepository.GetAllAsync(cancellationToken);
            int maxSeq = existingTickets.Count;
            foreach (var t in existingTickets)
            {
                if (int.TryParse(t.Id, out var numId) && numId > maxSeq) maxSeq = numId;
                var coMatch = System.Text.RegularExpressions.Regex.Match(t.TicketNumber ?? "", @"^CO-\d{2}-[OR](\d{5})$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (coMatch.Success && int.TryParse(coMatch.Groups[1].Value, out var coSeq) && coSeq > maxSeq) maxSeq = coSeq;
            }
            var nextSeq = (maxSeq + 1) % 100000;
            if (nextSeq <= 0) nextSeq = 1;

            var isRwa =
                (!string.IsNullOrWhiteSpace(command.ReportedBy) && command.ReportedBy.IndexOf("RWA", StringComparison.OrdinalIgnoreCase) >= 0) ||
                (string.IsNullOrWhiteSpace(command.FlatNumber) &&
                    ((command.BlockName ?? string.Empty).IndexOf("Common", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (command.ApartmentName ?? string.Empty).IndexOf("Common", StringComparison.OrdinalIgnoreCase) >= 0));
            var sourceCode = isRwa ? "R" : "O";
            var yy = DateTime.UtcNow.ToString("yy");

            var requestedStatus = string.Equals(command.Status?.Trim(), "Draft", StringComparison.OrdinalIgnoreCase)
                ? "Draft"
                : "Reported";

            var entity = new MaintenanceRequestEntity
            {
                Id = string.IsNullOrWhiteSpace(command.Id) ? $"maint-{DateTime.UtcNow.Ticks}" : command.Id.Trim(),
                TicketNumber = $"CO-{yy}-{sourceCode}{nextSeq:D5}",
                Title = (command.Title ?? string.Empty).Trim(),
                Description = (command.Description ?? string.Empty).Trim(),
                Category = (command.Category ?? string.Empty).Trim(),
                Priority = string.IsNullOrWhiteSpace(command.Priority) ? "Normal" : command.Priority.Trim(),
                Status = requestedStatus,
                ReportedDate = string.IsNullOrWhiteSpace(command.ReportedDate)
                    ? DateTime.UtcNow.ToString("yyyy-MM-dd")
                    : command.ReportedDate.Trim(),
                PropertyId = command.ApartmentId ?? string.Empty,
                PropertyName = command.ApartmentName ?? string.Empty,
                BlockId = command.BlockId,
                BlockName = command.BlockName,
                FloorId = command.FloorId,
                FlatNumber = command.FlatNumber,
                LocationDescription = command.LocationDescription,
                ReportedBy = string.IsNullOrWhiteSpace(command.ReportedBy) ? "Admin Portal" : command.ReportedBy.Trim(),
                Attachments = (command.Attachments ?? new List<MaintenanceAttachmentDto>())
                    .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Url))
                    .Select((a, idx) => new MaintenanceAttachmentEntity
                    {
                        Id = string.IsNullOrWhiteSpace(a.Id) ? $"att-{idx + 1}" : a.Id.Trim(),
                        Url = a.Url.Trim(),
                        FileName = string.IsNullOrWhiteSpace(a.FileName) ? "attachment" : a.FileName.Trim(),
                        FileType = a.FileType,
                        FileSizeFormatted = a.FileSizeFormatted
                    })
                    .ToList()
            };

            var created = await _commandRepository.AddRequestAsync(entity, cancellationToken);
            return MapToDetailDto(created);
        }

        public async Task<MaintenanceTicketDetailDto?> UpdateTicketAsync(UpdateMaintenanceTicketCommand command, CancellationToken cancellationToken = default)
        {
            var existing = await _queryRepository.GetByIdAsync(command.Id, cancellationToken);
            if (existing == null) return null;

            existing.Title = (command.Title ?? string.Empty).Trim();
            existing.Description = (command.Description ?? string.Empty).Trim();
            existing.Category = (command.Category ?? string.Empty).Trim();
            existing.Priority = string.IsNullOrWhiteSpace(command.Priority) ? existing.Priority : command.Priority.Trim();

            if (!string.IsNullOrWhiteSpace(command.Status))
            {
                existing.Status = string.Equals(command.Status.Trim(), "Draft", StringComparison.OrdinalIgnoreCase)
                    ? "Draft"
                    : (existing.Status.Equals("Draft", StringComparison.OrdinalIgnoreCase) ? "Reported" : command.Status.Trim());
            }
            if (!string.IsNullOrWhiteSpace(command.ApartmentId)) existing.PropertyId = command.ApartmentId;
            if (!string.IsNullOrWhiteSpace(command.ApartmentName)) existing.PropertyName = command.ApartmentName;
            if (command.BlockId != null) existing.BlockId = string.IsNullOrWhiteSpace(command.BlockId) ? null : command.BlockId;
            if (command.BlockName != null) existing.BlockName = command.BlockName;
            if (command.FloorId != null) existing.FloorId = string.IsNullOrWhiteSpace(command.FloorId) ? null : command.FloorId;
            if (command.FlatNumber != null) existing.FlatNumber = string.IsNullOrWhiteSpace(command.FlatNumber) ? null : command.FlatNumber;
            if (command.LocationDescription != null) existing.LocationDescription = command.LocationDescription;
            if (command.Attachments != null)
            {
                existing.Attachments = command.Attachments
                    .Where(a => a != null && !string.IsNullOrWhiteSpace(a.Url))
                    .Select((a, idx) => new MaintenanceAttachmentEntity
                    {
                        Id = string.IsNullOrWhiteSpace(a.Id) ? $"att-{idx + 1}" : a.Id.Trim(),
                        Url = a.Url.Trim(),
                        FileName = string.IsNullOrWhiteSpace(a.FileName) ? "attachment" : a.FileName.Trim(),
                        FileType = a.FileType,
                        FileSizeFormatted = a.FileSizeFormatted
                    })
                    .ToList();
            }

            var updated = await _commandRepository.UpdateRequestAsync(existing, cancellationToken);
            return updated == null ? null : MapToDetailDto(updated);
        }

        public async Task<bool> UpdateStatusAsync(UpdateMaintenanceStatusCommand command, CancellationToken cancellationToken = default)
        {
            var existing = await _queryRepository.GetByIdAsync(command.Id, cancellationToken);
            if (existing == null) return false;

            existing.Status = command.Status;
            if (command.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            {
                existing.CompletedDate = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");
            }
            else if (command.Status.Equals("In Progress", StringComparison.OrdinalIgnoreCase) ||
                     command.Status.Equals("Assigned", StringComparison.OrdinalIgnoreCase))
            {
                existing.CompletedDate = null;
            }

            await _commandRepository.UpdateRequestAsync(existing, cancellationToken);
            return true;
        }

        public async Task<MaintenanceTicketDetailDto?> AllocateAgencyAsync(AllocateAgencyToMaintenanceCommand command, CancellationToken cancellationToken = default)
        {
            var existing = await _queryRepository.GetByIdAsync(command.MaintenanceId, cancellationToken);
            if (existing == null) return null;

            var agency = await _agencyQueryRepository.GetByIdAsync(command.AgencyId, cancellationToken);
            existing.AssignedAgencyId = command.AgencyId;
            existing.AssignedAgencyName = agency?.Name ?? "Assigned Agency";
            existing.AssignedPersonnel = command.PersonnelNames ?? new List<string>();
            existing.ScheduledDate = command.ScheduledDate;
            existing.ScheduledTime = command.ScheduledTimeSlot;
            existing.Status = "Assigned";

            var updated = await _commandRepository.UpdateRequestAsync(existing, cancellationToken);
            return updated == null ? null : MapToDetailDto(updated);
        }

        public async Task<MaintenanceFeedbackDto?> AddFeedbackAsync(AddMaintenanceFeedbackCommand command, CancellationToken cancellationToken = default)
        {
            var existing = await _queryRepository.GetByIdAsync(command.MaintenanceId, cancellationToken);
            if (existing == null) return null;

            var fb = new MaintenanceFeedbackEntity
            {
                Id = $"fb-{DateTime.UtcNow.Ticks}",
                MaintenanceRequestId = command.MaintenanceId,
                AdminName = command.AdminName ?? "Super Admin",
                Message = command.Message.Trim(),
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                Status = command.Status ?? "Sent"
            };

            existing.AdminFeedback.Add(fb);
            await _commandRepository.UpdateRequestAsync(existing, cancellationToken);

            return new MaintenanceFeedbackDto
            {
                Id = fb.Id,
                AdminName = fb.AdminName,
                Message = fb.Message,
                Timestamp = fb.Timestamp,
                Status = fb.Status
            };
        }

        public Task<bool> DeleteTicketAsync(DeleteMaintenanceTicketCommand command, CancellationToken cancellationToken = default)
        {
            return _commandRepository.DeleteRequestAsync(command.Id, cancellationToken);
        }

        public static MaintenanceTicketDetailDto MapToDetailDto(MaintenanceRequestEntity r)
        {
            return new MaintenanceTicketDetailDto
            {
                Id = r.Id,
                TicketNumber = r.TicketNumber,
                Title = r.Title,
                Description = r.Description,
                Category = r.Category,
                Priority = r.Priority,
                Status = r.Status,
                ReportedDate = r.ReportedDate,
                ApartmentId = r.PropertyId,
                ApartmentName = r.PropertyName,
                BlockId = r.BlockId,
                BlockName = r.BlockName,
                FloorId = r.FloorId,
                FloorName = r.FloorName,
                FlatNumber = r.FlatNumber,
                LocationDescription = r.LocationDescription,
                ReportedBy = r.ReportedBy,
                Attachments = (r.Attachments ?? new List<MaintenanceAttachmentEntity>())
                    .Select(a => new MaintenanceAttachmentDto
                    {
                        Id = a.Id,
                        Url = a.Url,
                        FileName = a.FileName,
                        FileType = a.FileType,
                        FileSizeFormatted = a.FileSizeFormatted
                    })
                    .ToList(),
                AssignedAgencyId = r.AssignedAgencyId,
                AssignedAgencyName = r.AssignedAgencyName,
                AssignedPersonnel = r.AssignedPersonnel ?? new List<string>(),
                ScheduledDate = r.ScheduledDate,
                ScheduledTime = r.ScheduledTime,
                CreatedAt = DateTime.SpecifyKind(r.CreatedAt, DateTimeKind.Utc),
                ResolutionNotes = r.ResolutionNotes,
                CompletedDate = r.CompletedDate,
                AdminFeedback = r.AdminFeedback.Select(f => new MaintenanceFeedbackDto
                {
                    Id = f.Id,
                    AdminName = f.AdminName,
                    Message = f.Message,
                    Timestamp = f.Timestamp,
                    Status = f.Status
                }).ToList()
            };
        }

        public static MaintenanceTicketDto MapToDto(MaintenanceRequestEntity r)
        {
            return new MaintenanceTicketDto
            {
                Id = r.Id,
                TicketNumber = r.TicketNumber,
                Title = r.Title,
                Description = r.Description,
                Category = r.Category,
                Priority = r.Priority,
                Status = r.Status,
                ReportedDate = r.ReportedDate,
                ApartmentId = r.PropertyId,
                ApartmentName = r.PropertyName,
                BlockId = r.BlockId,
                BlockName = r.BlockName,
                FloorId = r.FloorId,
                FloorName = r.FloorName,
                FlatNumber = r.FlatNumber,
                LocationDescription = r.LocationDescription,
                ReportedBy = r.ReportedBy,
                Attachments = (r.Attachments ?? new List<MaintenanceAttachmentEntity>())
                    .Select(a => new MaintenanceAttachmentDto
                    {
                        Id = a.Id,
                        Url = a.Url,
                        FileName = a.FileName,
                        FileType = a.FileType,
                        FileSizeFormatted = a.FileSizeFormatted
                    })
                    .ToList(),
                AssignedAgencyId = r.AssignedAgencyId,
                AssignedAgencyName = r.AssignedAgencyName,
                AssignedPersonnel = r.AssignedPersonnel ?? new List<string>(),
                ScheduledDate = r.ScheduledDate,
                ScheduledTime = r.ScheduledTime,
                CreatedAt = DateTime.SpecifyKind(r.CreatedAt, DateTimeKind.Utc)
            };
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using beeproperties.admin.webapi.models.DTO.Helper;
using beeproperties.admin.webapi.repository.Portal;

namespace beeproperties.admin.webapi.Controllers
{
    [ApiController]
    [Route("api")]
    public class PortalController : ControllerBase
    {
        private readonly IPortalRepository _portalRepository;

        public PortalController(IPortalRepository portalRepository)
        {
            _portalRepository = portalRepository;
        }

        // ==========================================
        // Community Amenities, Bookings & Announcements
        // ==========================================
        [HttpGet("Community/amenities")]
        public async Task<IActionResult> GetAmenities([FromQuery] string? communityId, [FromQuery] string? propertyId, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetAmenitiesAsync(communityId, propertyId, ct);
            return Ok(new SuccessResponse<object>(data, "Amenities retrieved."));
        }

        [HttpGet("Community/bookings")]
        public async Task<IActionResult> GetBookings([FromQuery] string? propertyId, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetAmenityBookingsAsync(propertyId, ct);
            return Ok(new SuccessResponse<object>(data, "Amenity bookings retrieved."));
        }

        [HttpPost("Community/bookings")]
        public async Task<IActionResult> CreateBooking([FromBody] PortalAmenityBookingEntity body, CancellationToken ct = default)
        {
            var existing = await _portalRepository.GetAmenityBookingsAsync(body.PropertyId, ct);
            var hasOverlap = existing.Any(b =>
                string.Equals(b.AmenityId, body.AmenityId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(b.BookingDate, body.BookingDate, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(b.TimeSlot?.Trim(), body.TimeSlot?.Trim(), StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(b.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(b.Status, "Rejected", StringComparison.OrdinalIgnoreCase));
            if (hasOverlap)
            {
                return Conflict(new SuccessResponse("This amenity slot is already booked for the selected date and time.", StatusCodes.Status409Conflict) { Success = false });
            }
            var data = await _portalRepository.SaveAmenityBookingAsync(null, body, ct);
            return Ok(new SuccessResponse<PortalAmenityBookingEntity>(data, "Amenity booking created."));
        }

        [HttpPatch("Community/bookings/{id}")]
        public async Task<IActionResult> UpdateBooking([FromRoute] string id, [FromBody] PortalAmenityBookingEntity body, CancellationToken ct = default)
        {
            var data = await _portalRepository.SaveAmenityBookingAsync(id, body, ct);
            return Ok(new SuccessResponse<PortalAmenityBookingEntity>(data, "Amenity booking updated."));
        }

        [HttpGet("Community/announcements")]
        public async Task<IActionResult> GetAnnouncements([FromQuery] string? propertyId, [FromQuery] bool includeUnpublished = false, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetAnnouncementsAsync(propertyId, includeUnpublished, ct);
            return Ok(new SuccessResponse<List<PortalAnnouncementEntity>>(data, "Announcements retrieved."));
        }

        [HttpPost("Community/announcements")]
        public async Task<IActionResult> CreateAnnouncement([FromBody] PortalAnnouncementEntity body, CancellationToken ct = default)
        {
            var statusNormalized = (body.Status ?? "Published").Trim();
            if (string.Equals(statusNormalized, "Scheduled", StringComparison.OrdinalIgnoreCase) && !body.ScheduledAt.HasValue)
            {
                return BadRequest(new SuccessResponse("ScheduledAt is required when scheduling an announcement.", StatusCodes.Status400BadRequest) { Success = false });
            }

            var data = await _portalRepository.SaveAnnouncementAsync(body, ct);
            var msg = data.Status switch
            {
                "Scheduled" => "Announcement scheduled.",
                "Draft" => "Announcement saved as draft.",
                _ => "Announcement published."
            };
            return Ok(new SuccessResponse<PortalAnnouncementEntity>(data, msg));
        }

        [HttpPut("Community/announcements/{id}")]
        public async Task<IActionResult> UpdateAnnouncement([FromRoute] string id, [FromBody] PortalAnnouncementEntity body, CancellationToken ct = default)
        {
            body.Id = id;
            var statusNormalized = (body.Status ?? "Published").Trim();
            if (string.Equals(statusNormalized, "Scheduled", StringComparison.OrdinalIgnoreCase) && !body.ScheduledAt.HasValue)
            {
                return BadRequest(new SuccessResponse("ScheduledAt is required when scheduling an announcement.", StatusCodes.Status400BadRequest) { Success = false });
            }

            var data = await _portalRepository.SaveAnnouncementAsync(body, ct);
            return Ok(new SuccessResponse<PortalAnnouncementEntity>(data, $"Announcement updated ({data.Status})."));
        }

        [HttpPost("Community/announcements/{id}/publish")]
        public async Task<IActionResult> PublishAnnouncementNow([FromRoute] string id, CancellationToken ct = default)
        {
            if (!int.TryParse(id, out var numericId) || numericId <= 0)
            {
                return BadRequest(new SuccessResponse("Invalid announcement ID.", StatusCodes.Status400BadRequest) { Success = false });
            }

            var data = await _portalRepository.PublishAnnouncementNowAsync(numericId, ct);
            if (data == null)
            {
                return NotFound(new SuccessResponse("Announcement not found.", StatusCodes.Status404NotFound) { Success = false });
            }
            return Ok(new SuccessResponse<PortalAnnouncementEntity>(data, "Announcement published."));
        }

        [HttpDelete("Community/announcements/{id}")]
        public async Task<IActionResult> DeleteAnnouncement([FromRoute] string id, CancellationToken ct = default)
        {
            var ok = await _portalRepository.DeleteAnnouncementAsync(id, ct);
            return ok ? Ok(new SuccessResponse("Announcement deleted.")) : NotFound(new SuccessResponse("Announcement not found.", 404) { Success = false });
        }

        // ==========================================
        // Notifications
        // ==========================================
        [HttpGet("Auth/notifications")]
        public async Task<IActionResult> GetNotifications([FromQuery] string? targetPortal, [FromQuery] string? propertyId, [FromQuery] int limit = 50, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetNotificationsAsync(targetPortal, propertyId, limit, ct);
            return Ok(new SuccessResponse<List<PortalNotificationEntity>>(data, "Notifications retrieved."));
        }

        [HttpPost("Auth/notifications")]
        public async Task<IActionResult> AddNotification([FromBody] PortalNotificationEntity body, CancellationToken ct = default)
        {
            var data = await _portalRepository.AddNotificationAsync(body, ct);
            return Ok(new SuccessResponse<PortalNotificationEntity>(data, "Notification created."));
        }

        [HttpPatch("Auth/notifications/{id}/read")]
        public async Task<IActionResult> MarkNotificationRead([FromRoute] string id, CancellationToken ct = default)
        {
            var ok = await _portalRepository.MarkNotificationReadAsync(id, ct);
            return ok ? Ok(new SuccessResponse("Notification marked as read.")) : NotFound(new SuccessResponse("Notification not found.", 404) { Success = false });
        }

        // ==========================================
        // Property Residents, Vehicles, Pets, Dues & Registrations
        // ==========================================
        [HttpGet("Property/residents")]
        [HttpGet("Property/{id}/residents")]
        public async Task<IActionResult> GetResidents([FromRoute] string? id, [FromQuery] string? flatId = null, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetResidentsAsync(id, flatId, ct);
            return Ok(new SuccessResponse<List<PortalResidentDto>>(data, "Residents retrieved."));
        }

        [HttpPost("Property/residents")]
        [HttpPost("Property/{id}/residents")]
        public async Task<IActionResult> AddResident([FromRoute] string? id, [FromBody] PortalResidentDto body, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(id)) body.PropertyId = id;
            var data = await _portalRepository.SaveResidentAsync(body, ct);
            return Ok(new SuccessResponse<PortalResidentDto>(data, "Resident added."));
        }

        [HttpDelete("Property/residents/{residentId}")]
        public async Task<IActionResult> DeleteResident([FromRoute] string residentId, CancellationToken ct = default)
        {
            var ok = await _portalRepository.DeleteResidentAsync(residentId, ct);
            return ok ? Ok(new SuccessResponse("Resident removed.")) : NotFound(new SuccessResponse("Resident not found.", 404) { Success = false });
        }

        // ==========================================
        // Flat Tenancy Management (Owner Add/Replace/Remove Tenant -> RWA Approval)
        // ==========================================
        [HttpGet("Property/tenancies")]
        [HttpGet("Property/{id}/tenancies")]
        public async Task<IActionResult> GetFlatTenancies(
            [FromRoute] string? id,
            [FromQuery] string? flatId = null,
            [FromQuery] string? status = null,
            CancellationToken ct = default)
        {
            var data = await _portalRepository.GetFlatTenanciesAsync(id, flatId, status, ct);
            return Ok(new SuccessResponse<List<PortalFlatTenancyDto>>(data, "Flat tenancies retrieved."));
        }

        [HttpPost("Property/tenancies")]
        [HttpPost("Property/{id}/tenancies")]
        public async Task<IActionResult> RequestFlatTenancy(
            [FromRoute] string? id,
            [FromBody] PortalFlatTenancyDto body,
            CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(id)) body.PropertyId = id;
            var data = await _portalRepository.RequestFlatTenancyAsync(body, ct);

            var action = (body.ActionType ?? "ADD_TENANT").Trim().ToUpperInvariant();
            if (action != "REMOVE_TENANT")
            {
                await _portalRepository.AddNotificationAsync(new PortalNotificationEntity
                {
                    PropertyId = data?.PropertyId ?? body.PropertyId,
                    TargetPortal = "Resident",
                    Title = action == "REPLACE_TENANT" ? "Tenant Replaced for Flat" : "New Tenant Activated for Flat",
                    Message = $"Flat {data?.FlatNumber ?? body.FlatNumber} owner activated tenant {body.TenantName} ({body.TenantPhone}) directly with immediate access.",
                    NotificationType = "info",
                    RelatedType = "FlatTenancy",
                    RelatedId = data?.Id
                }, ct);
            }
            else
            {
                await _portalRepository.AddNotificationAsync(new PortalNotificationEntity
                {
                    PropertyId = data?.PropertyId ?? body.PropertyId,
                    TargetPortal = "RWA",
                    Title = "Tenant Vacated by Owner",
                    Message = $"Flat {data?.FlatNumber ?? body.FlatNumber} owner removed previous tenant and reclaimed flat control.",
                    NotificationType = "info",
                    RelatedType = "FlatTenancy",
                    RelatedId = data?.Id
                }, ct);
            }

            return Ok(new SuccessResponse<PortalFlatTenancyDto?>(
                data,
                action == "REMOVE_TENANT"
                    ? "Previous tenant removed and flat ownership restored."
                    : action == "REPLACE_TENANT"
                        ? "Previous tenant replaced and new tenant activated immediately."
                        : "New tenant added and activated immediately."));
        }

        public sealed class ReviewTenancyBody
        {
            public string Status { get; set; } = "Approved";
            public string? ReviewedBy { get; set; }
            public string? ReviewNotes { get; set; }
        }

        [HttpPatch("Property/tenancies/{tenancyId}/review")]
        public async Task<IActionResult> ReviewFlatTenancy(
            [FromRoute] string tenancyId,
            [FromBody] ReviewTenancyBody body,
            CancellationToken ct = default)
        {
            var ok = await _portalRepository.ReviewFlatTenancyAsync(tenancyId, body.Status, body.ReviewedBy, body.ReviewNotes, ct);
            if (!ok)
            {
                return NotFound(new SuccessResponse("Tenancy request not found.", 404) { Success = false });
            }

            if (string.Equals(body.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                var matches = await _portalRepository.GetFlatTenanciesAsync(null, null, null, ct);
                var approved = matches.FirstOrDefault(t => string.Equals(t.Id, tenancyId, StringComparison.OrdinalIgnoreCase));
                if (approved != null)
                {
                    await _portalRepository.AddNotificationAsync(new PortalNotificationEntity
                    {
                        PropertyId = approved.PropertyId,
                        TargetPortal = "Resident",
                        Title = $"Tenant Approved for Flat {approved.FlatNumber}",
                        Message = $"{approved.TenantName} has been approved by RWA as temporary owner of Flat {approved.FlatNumber}. All flat service and gate requests are now active under the tenant.",
                        NotificationType = "info",
                        RelatedType = "FlatTenancy",
                        RelatedId = approved.Id
                    }, ct);
                }
            }

            return Ok(new SuccessResponse("Tenancy request reviewed successfully."));
        }

        [HttpGet("Property/vehicles")]
        [HttpGet("Property/{id}/vehicles")]
        public async Task<IActionResult> GetVehicles([FromRoute] string? id, [FromQuery] string? flatNumber, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetVehiclesAsync(id, flatNumber, ct);
            return Ok(new SuccessResponse<List<PortalVehicleEntity>>(data, "Vehicles retrieved."));
        }

        [HttpPost("Property/vehicles")]
        [HttpPost("Property/{id}/vehicles")]
        public async Task<IActionResult> AddVehicle([FromRoute] string? id, [FromBody] PortalVehicleEntity body, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(id)) body.PropertyId = id;
            var data = await _portalRepository.SaveVehicleAsync(body, ct);
            return Ok(new SuccessResponse<PortalVehicleEntity>(data, "Vehicle saved."));
        }

        [HttpDelete("Property/vehicles/{vehicleId}")]
        public async Task<IActionResult> DeleteVehicle([FromRoute] string vehicleId, CancellationToken ct = default)
        {
            var ok = await _portalRepository.DeleteVehicleAsync(vehicleId, ct);
            return ok ? Ok(new SuccessResponse("Vehicle removed.")) : NotFound(new SuccessResponse("Vehicle not found.", 404) { Success = false });
        }

        [HttpGet("Property/pets")]
        [HttpGet("Property/{id}/pets")]
        public async Task<IActionResult> GetPets([FromRoute] string? id, [FromQuery] string? flatNumber, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetPetsAsync(id, flatNumber, ct);
            return Ok(new SuccessResponse<List<PortalPetEntity>>(data, "Pets retrieved."));
        }

        [HttpPost("Property/pets")]
        [HttpPost("Property/{id}/pets")]
        public async Task<IActionResult> AddPet([FromRoute] string? id, [FromBody] PortalPetEntity body, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(id)) body.PropertyId = id;
            var data = await _portalRepository.SavePetAsync(body, ct);
            return Ok(new SuccessResponse<PortalPetEntity>(data, "Pet saved."));
        }

        [HttpDelete("Property/pets/{petId}")]
        public async Task<IActionResult> DeletePet([FromRoute] string petId, CancellationToken ct = default)
        {
            var ok = await _portalRepository.DeletePetAsync(petId, ct);
            return ok ? Ok(new SuccessResponse("Pet removed.")) : NotFound(new SuccessResponse("Pet not found.", 404) { Success = false });
        }

        [HttpGet("Property/dues")]
        [HttpGet("Property/{id}/dues")]
        public async Task<IActionResult> GetDues([FromRoute] string? id, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetMaintenanceDuesAsync(id, ct);
            return Ok(new SuccessResponse<List<PortalMaintenanceDueEntity>>(data, "Maintenance dues retrieved."));
        }

        [HttpGet("Property/finance-summary")]
        [HttpGet("Property/{id}/finance-summary")]
        public async Task<IActionResult> GetFinanceSummary([FromRoute] string? id, CancellationToken ct = default)
        {
            var dues = await _portalRepository.GetMaintenanceDuesAsync(id, ct);
            var totalBilled = dues.Sum(d => d.Amount);
            var collected = dues.Where(d => d.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)).Sum(d => d.Amount);
            var pending = dues.Where(d => !d.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)).Sum(d => d.Amount);
            var summary = new
            {
                totalBilled,
                totalCollected = collected,
                totalPending = pending,
                collectionRate = totalBilled > 0 ? Math.Round(collected / totalBilled * 100, 1) : 0,
                paidCount = dues.Count(d => d.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)),
                pendingCount = dues.Count(d => !d.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)),
                transactions = dues.Where(d => d.PaidDate.HasValue).ToList()
            };
            return Ok(new SuccessResponse<object>(summary, "Finance summary retrieved."));
        }

        public sealed class PayDueBody
        {
            public string PaymentMethod { get; set; } = "UPI";
            public string? TransactionRef { get; set; }
        }

        [HttpPatch("Property/dues/{dueId}/pay")]
        public async Task<IActionResult> PayDue([FromRoute] string dueId, [FromBody] PayDueBody? body, CancellationToken ct = default)
        {
            var ok = await _portalRepository.PayMaintenanceDueAsync(dueId, body?.PaymentMethod ?? "UPI", body?.TransactionRef, ct);
            return ok ? Ok(new SuccessResponse("Due marked as paid.")) : NotFound(new SuccessResponse("Due not found.", 404) { Success = false });
        }

        [HttpGet("Property/registrations")]
        [HttpGet("Property/{id}/registrations")]
        public async Task<IActionResult> GetRegistrations([FromRoute] string? id, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetRegistrationRequestsAsync(id, ct);
            return Ok(new SuccessResponse<List<PortalRegistrationRequestEntity>>(data, "Registration requests retrieved."));
        }

        [HttpPost("Property/registrations")]
        [HttpPost("Property/{id}/registrations")]
        public async Task<IActionResult> CreateRegistration([FromRoute] string? id, [FromBody] PortalRegistrationRequestEntity body, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(id)) body.PropertyId = id;
            var data = await _portalRepository.SaveRegistrationRequestAsync(body, ct);
            return Ok(new SuccessResponse<PortalRegistrationRequestEntity>(data, "Registration request submitted."));
        }

        public sealed class ReviewRegistrationBody
        {
            public string Status { get; set; } = "Approved";
            public string? ReviewedBy { get; set; }
            public string? Notes { get; set; }
        }

        [HttpPatch("Property/registrations/{regId}/review")]
        public async Task<IActionResult> ReviewRegistration([FromRoute] string regId, [FromBody] ReviewRegistrationBody body, CancellationToken ct = default)
        {
            var ok = await _portalRepository.ReviewRegistrationRequestAsync(regId, body.Status, body.ReviewedBy, body.Notes, ct);
            return ok ? Ok(new SuccessResponse("Registration request reviewed.")) : NotFound(new SuccessResponse("Registration request not found.", 404) { Success = false });
        }

        // ==========================================
        // Agency Governance Hierarchy (Team & Access)
        // ==========================================
        [HttpGet("Agency/governance")]
        [HttpGet("Agency/{id}/governance")]
        public async Task<IActionResult> GetGovernance([FromRoute] string? id, CancellationToken ct = default)
        {
            var data = await _portalRepository.GetGovernanceMembersAsync(id, ct);
            return Ok(new SuccessResponse<List<PortalGovernanceMemberEntity>>(data, "Governance members retrieved."));
        }

        [HttpPost("Agency/governance")]
        [HttpPost("Agency/{id}/governance")]
        public async Task<IActionResult> AddGovernance([FromRoute] string? id, [FromBody] PortalGovernanceMemberEntity body, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(id)) body.AgencyId = id;
            var data = await _portalRepository.SaveGovernanceMemberAsync(body, ct);
            return Ok(new SuccessResponse<PortalGovernanceMemberEntity>(data, "Governance member saved."));
        }

        [HttpDelete("Agency/governance/{memberId}")]
        public async Task<IActionResult> DeleteGovernance([FromRoute] string memberId, CancellationToken ct = default)
        {
            var ok = await _portalRepository.DeleteGovernanceMemberAsync(memberId, ct);
            return ok ? Ok(new SuccessResponse("Governance member removed.")) : NotFound(new SuccessResponse("Governance member not found.", 404) { Success = false });
        }

        [HttpGet("Portal/users")]
        public async Task<IActionResult> GetPortalUsers(CancellationToken ct = default)
        {
            var data = await _portalRepository.GetAuthUsersAsync(ct);
            return Ok(new SuccessResponse<List<PortalGovernanceMemberEntity>>(data, "Portal users retrieved."));
        }
    }
}

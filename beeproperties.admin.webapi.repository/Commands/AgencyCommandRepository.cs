using System.Data;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Helpers;
using Dapper;

namespace beeproperties.admin.webapi.repository.Commands
{
    public class AgencyCommandRepository : IAgencyCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public AgencyCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<AgencyEntity> AddAsync(AgencyEntity entity, CancellationToken cancellationToken = default)
        {
            return await SaveInternalAsync(null, entity, cancellationToken) ?? entity;
        }

        public async Task<AgencyEntity?> UpdateAsync(AgencyEntity entity, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(entity.Id)) return null;
            return await SaveInternalAsync(entity.Id, entity, cancellationToken);
        }

        public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Agency].[usp_DeleteAgency]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return affected > 0;
        }

        private async Task<AgencyEntity?> SaveInternalAsync(string? idOrKey, AgencyEntity entity, CancellationToken cancellationToken)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var savedId = await conn.ExecuteScalarAsync<string>(
                new CommandDefinition(
                    "[Agency].[usp_SaveAgencyGraph]",
                    new
                    {
                        IdOrKey = idOrKey,
                        AgencyCode = string.IsNullOrWhiteSpace(idOrKey) ? entity.Id : null,
                        entity.Name,
                        PrimaryCategory = entity.Category,
                        Categories = RepositorySqlHelper.SerializeOrNull(entity.Categories),
                        entity.LogoText,
                        entity.ContactPerson,
                        entity.Phone,
                        entity.Email,
                        entity.AgreementStatus,
                        entity.AvailabilityStatus,
                        entity.RegistrationRefNumber,
                        entity.RegistrationStatus,
                        entity.SubmissionDate,
                        entity.TermsAccepted,
                        entity.DeclarationAccepted,
                        AgentDetails = RepositorySqlHelper.SerializeOrNull(entity.Agent),
                        CompanyDetails = RepositorySqlHelper.SerializeOrNull(entity.Company),
                        ContactDetails = RepositorySqlHelper.SerializeOrNull(entity.Contacts),
                        PersonnelJson = RepositorySqlHelper.SerializeOrNull(entity.Personnel),
                        ServicesJson = RepositorySqlHelper.SerializeOrNull(entity.Services),
                        DocumentsJson = RepositorySqlHelper.SerializeOrNull(entity.Documents),
                        AssignmentsJson = RepositorySqlHelper.SerializeOrNull(entity.PropertyAssignments),
                        HistoryJson = RepositorySqlHelper.SerializeOrNull(entity.ApprovalHistory)
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return string.IsNullOrWhiteSpace(savedId)
                ? null
                : await RepositorySqlHelper.LoadAgencyByIdAsync(conn, savedId, cancellationToken);
        }
    }
}

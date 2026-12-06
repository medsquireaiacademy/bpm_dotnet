using System.Data;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Helpers;
using Dapper;

namespace beeproperties.admin.webapi.repository.Commands
{
    public class CommunityCommandRepository : ICommunityCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public CommunityCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<CommunityEntity> AddAsync(CommunityEntity entity, CancellationToken cancellationToken = default)
        {
            return await SaveInternalAsync(null, entity, cancellationToken) ?? entity;
        }

        public async Task<CommunityEntity?> UpdateAsync(CommunityEntity entity, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(entity.Id)) return null;
            return await SaveInternalAsync(entity.Id, entity, cancellationToken);
        }

        public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Community].[usp_DeleteCommunity]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return affected > 0;
        }

        private async Task<CommunityEntity?> SaveInternalAsync(string? idOrKey, CommunityEntity entity, CancellationToken cancellationToken)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var code = string.IsNullOrWhiteSpace(entity.Id) ? $"COMM-{DateTime.UtcNow:yyyyMMddHHmmss}" : entity.Id;
            var savedId = await conn.ExecuteScalarAsync<string>(
                new CommandDefinition(
                    "[Community].[usp_SaveCommunity]",
                    new
                    {
                        IdOrKey = idOrKey,
                        Code = code,
                        entity.Name,
                        entity.Tagline,
                        entity.Description,
                        entity.Address,
                        entity.City,
                        entity.State,
                        entity.Zip,
                        entity.AerialImage,
                        TotalProperties = entity.TotalApartments,
                        entity.TotalBlocks,
                        entity.TotalFloors,
                        entity.TotalFlats,
                        entity.Valuation,
                        EstablishedYear = entity.Established,
                        AmenitiesJson = RepositorySqlHelper.SerializeOrNull(entity.Amenities)
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return string.IsNullOrWhiteSpace(savedId)
                ? null
                : await RepositorySqlHelper.LoadCommunityByIdAsync(conn, savedId, cancellationToken);
        }
    }
}

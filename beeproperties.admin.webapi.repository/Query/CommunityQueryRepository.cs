using System.Data;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Helpers;
using beeproperties.admin.webapi.repository.Query.Interface;
using Dapper;

namespace beeproperties.admin.webapi.repository.Query
{
    public class CommunityQueryRepository : ICommunityQueryRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public CommunityQueryRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<CommunityEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Community].[usp_GetAllCommunities]", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadCommunitiesAsync(multi);
        }

        public async Task<CommunityEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await RepositorySqlHelper.LoadCommunityByIdAsync(conn, id, cancellationToken);
        }

        public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
        {
            return await GetByIdAsync(id, cancellationToken) != null;
        }
    }
}

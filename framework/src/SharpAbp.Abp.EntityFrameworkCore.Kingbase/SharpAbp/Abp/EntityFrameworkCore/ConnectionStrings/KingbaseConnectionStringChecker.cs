using System;
using System.Threading.Tasks;
using KingbaseConnector;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.EntityFrameworkCore.ConnectionStrings
{
    [Dependency(ReplaceServices = true)]
    public class KingbaseConnectionStringChecker : IConnectionStringChecker, ITransientDependency
    {
        protected ILogger Logger { get; }

        public KingbaseConnectionStringChecker(ILogger<KingbaseConnectionStringChecker> logger)
        {
            Logger = Check.NotNull(logger, nameof(logger));
        }

        public virtual async Task<AbpConnectionStringCheckResult> CheckAsync(string connectionString)
        {
            Check.NotNullOrWhiteSpace(connectionString, nameof(connectionString));
            var result = new AbpConnectionStringCheckResult();
            try
            {
                await using var conn = new KingbaseConnection(connectionString);
                await conn.OpenAsync();
                result.Connected = true;
                result.DatabaseExists = true;
                await conn.CloseAsync();
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Kingbase connection check failed: {Message}", ex.Message);
                return result;
            }
        }
    }
}

using Kingbase.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DependencyInjection;

namespace SharpAbp.Abp.EntityFrameworkCore
{
    public static class AbpDbContextConfigurationContextKingbaseExtensions
    {
        public static DbContextOptionsBuilder UseKingbase(
            this AbpDbContextConfigurationContext context,
            KingbaseCompatibilityMode compatibilityMode = KingbaseCompatibilityMode.PostgreSql)
        {
            if (context.ExistingConnection != null)
            {
                return context.DbContextOptions.UseKingbase(context.ExistingConnection, compatibilityMode);
            }
            return context.DbContextOptions.UseKingbase(context.ConnectionString, compatibilityMode);
        }
    }
}

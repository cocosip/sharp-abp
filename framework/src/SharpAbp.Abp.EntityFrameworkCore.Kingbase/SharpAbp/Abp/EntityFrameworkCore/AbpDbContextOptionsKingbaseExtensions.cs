using System;
using Kingbase.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;

namespace SharpAbp.Abp.EntityFrameworkCore
{
    public static class AbpDbContextOptionsKingbaseExtensions
    {
        public static void UseKingbase(
            this AbpDbContextOptions options,
            KingbaseCompatibilityMode compatibilityMode = KingbaseCompatibilityMode.PostgreSql)
        {
            Check.NotNull(options, nameof(options));
            options.Configure(context => context.UseKingbase(compatibilityMode));
        }

        public static void UseKingbase<TDbContext>(
            this AbpDbContextOptions options,
            KingbaseCompatibilityMode compatibilityMode = KingbaseCompatibilityMode.PostgreSql)
            where TDbContext : AbpDbContext<TDbContext>
        {
            Check.NotNull(options, nameof(options));
            options.Configure<TDbContext>(context => context.UseKingbase(compatibilityMode));
        }
    }
}

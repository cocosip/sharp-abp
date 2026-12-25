using Microsoft.EntityFrameworkCore;
using SharpAbp.Abp.Data;

namespace Microsoft.EntityFrameworkCore
{
    public static class AbpKingbaseModelBuilderExtensions
    {
        public static void UseKingbase(this ModelBuilder modelBuilder)
        {
            modelBuilder.SetSharpAbpDatabaseProvider(DatabaseProvider.Kingbase);
        }

        public static bool IsUsingKingbase(this ModelBuilder modelBuilder)
        {
            return modelBuilder.GetSharpAbpDatabaseProvider() == DatabaseProvider.Kingbase;
        }
    }
}


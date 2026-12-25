using Microsoft.EntityFrameworkCore;
using SharpAbp.Abp.Data;

namespace Microsoft.EntityFrameworkCore
{
    public static class AbpOpenGaussModelBuilderExtensions
    {
        public static void UseOpenGauss(this ModelBuilder modelBuilder)
        {
            modelBuilder.SetSharpAbpDatabaseProvider(DatabaseProvider.OpenGauss);
        }

        public static bool IsUsingOpenGauss(this ModelBuilder modelBuilder)
        {
            return modelBuilder.GetSharpAbpDatabaseProvider() == DatabaseProvider.OpenGauss;
        }
    }
}


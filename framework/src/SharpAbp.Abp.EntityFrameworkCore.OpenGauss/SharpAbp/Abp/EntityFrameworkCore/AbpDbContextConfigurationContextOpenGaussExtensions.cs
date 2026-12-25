using Microsoft.EntityFrameworkCore;
using OpenGauss.EntityFrameworkCore;
using OpenGauss.EntityFrameworkCore.Infrastructure;
using Volo.Abp.EntityFrameworkCore.DependencyInjection;

namespace SharpAbp.Abp.EntityFrameworkCore
{
    public static class AbpDbContextConfigurationContextOpenGaussExtensions
    {
        public static DbContextOptionsBuilder UseOpenGauss(
            this AbpDbContextConfigurationContext context,
            System.Action<OpenGaussDbContextOptionsBuilder>? openGaussOptionsAction = null)
        {
            if (context.ExistingConnection != null)
            {
                return context.DbContextOptions.UseOpenGauss(context.ExistingConnection, openGaussOptionsAction);
            }
            return context.DbContextOptions.UseOpenGauss(context.ConnectionString, openGaussOptionsAction);
        }
    }
}


using System;
using Microsoft.EntityFrameworkCore;
using OpenGauss.EntityFrameworkCore;
using OpenGauss.EntityFrameworkCore.Infrastructure;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;

namespace SharpAbp.Abp.EntityFrameworkCore
{
    public static class AbpDbContextOptionsOpenGaussExtensions
    {
        public static void UseOpenGauss(
            this AbpDbContextOptions options,
            Action<OpenGaussDbContextOptionsBuilder>? openGaussOptionsAction = null)
        {
            Check.NotNull(options, nameof(options));
            options.Configure(context => context.UseOpenGauss(openGaussOptionsAction));
        }

        public static void UseOpenGauss<TDbContext>(
            this AbpDbContextOptions options,
            Action<OpenGaussDbContextOptionsBuilder>? openGaussOptionsAction = null)
            where TDbContext : AbpDbContext<TDbContext>
        {
            Check.NotNull(options, nameof(options));
            options.Configure<TDbContext>(context => context.UseOpenGauss(openGaussOptionsAction));
        }
    }
}

using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.EntityFrameworkCore.OpenGauss
{
    [DependsOn(typeof(SharpAbpEntityFrameworkCoreModule))]
    public class AbpEntityFrameworkCoreOpenGaussModule : AbpModule
    {
        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => ConfigureServicesAsync(context));
        }

        public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            return Task.CompletedTask;
        }
    }
}


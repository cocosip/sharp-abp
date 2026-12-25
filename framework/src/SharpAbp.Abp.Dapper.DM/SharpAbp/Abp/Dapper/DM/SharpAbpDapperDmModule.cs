using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.DM
{
    public class SharpAbpDapperDmModule : AbpModule
    {
        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => ConfigureServicesAsync(context));
        }

        public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            Configure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new DmBoolTypeMapping());
                options.TypeMappings.Add(new DmIntervalTypeMapping());
            });
            return Task.CompletedTask;
        }
    }
}

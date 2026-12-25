using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    public class SharpAbpDapperKingbaseModule : AbpModule
    {
        public override void ConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => ConfigureServicesAsync(context));
        }

        public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
        {
            Configure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new KingbaseTimeTypeMapping());
                options.TypeMappings.Add(new KingbaseIntervalTypeMapping());
            });
            return Task.CompletedTask;
        }
    }
}

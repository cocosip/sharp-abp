using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.MySQL
{
    [DependsOn(typeof(SharpAbpDapperModule))]
    public class SharpAbpDapperMySQLModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            PreConfigure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new MySqlDateTimeOffsetTypeMapping());
            });

            return Task.CompletedTask;
        }
    }
}

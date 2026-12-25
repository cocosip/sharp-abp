using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    [DependsOn(typeof(SharpAbpDapperModule))]
    public class SharpAbpDapperKingbaseModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            PreConfigure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new KingbaseCharTypeMapping());
                options.TypeMappings.Add(new KingbaseDateTimeTypeMapping());
                options.TypeMappings.Add(new KingbaseTimeTypeMapping());
                options.TypeMappings.Add(new KingbaseIntervalTypeMapping());
                options.TypeMappings.Add(new KingbaseUInt16TypeMapping());
            });
            return Task.CompletedTask;
        }
    }
}

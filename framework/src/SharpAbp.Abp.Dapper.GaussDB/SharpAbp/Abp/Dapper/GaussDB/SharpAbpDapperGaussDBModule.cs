using System.Data;
using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.GaussDB
{
    [DependsOn(typeof(SharpAbpDapperModule))]
    public class SharpAbpDapperGaussDBModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            PreConfigure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new GaussDBDateTimeOffsetTypeMapping());
                options.TypeMappings.Add(new GaussDBNumericTypeMapping<sbyte>(DbType.Int16, value => (short)value));
                options.TypeMappings.Add(new GaussDBNumericTypeMapping<ushort>(DbType.Int32, value => (int)value));
                options.TypeMappings.Add(new GaussDBNumericTypeMapping<uint>(DbType.Int64, value => (long)value));
                options.TypeMappings.Add(new GaussDBNumericTypeMapping<ulong>(DbType.Decimal, value => (decimal)value));
            });

            return Task.CompletedTask;
        }
    }
}

using System.Data;
using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.Oracle
{
    [DependsOn(typeof(SharpAbpDapperModule))]
    public class SharpAbpDapperOracleModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            PreConfigure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new OracleGuidTypeMapping());
                options.TypeMappings.Add(new OracleBoolTypeMapping());
                options.TypeMappings.Add(new OracleNumericTypeMapping<sbyte>(DbType.Int16, value => (short)value));
                options.TypeMappings.Add(new OracleNumericTypeMapping<ushort>(DbType.Int32, value => (int)value));
                options.TypeMappings.Add(new OracleNumericTypeMapping<uint>(DbType.Int64, value => (long)value));
                options.TypeMappings.Add(new OracleNumericTypeMapping<ulong>(DbType.Decimal, value => (decimal)value));
            });

            return Task.CompletedTask;
        }
    }
}

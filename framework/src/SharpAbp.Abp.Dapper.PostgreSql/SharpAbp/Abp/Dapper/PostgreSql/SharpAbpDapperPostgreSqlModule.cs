using System.Data;
using System.Threading.Tasks;
using Volo.Abp.Modularity;
using Volo.Abp.Threading;

namespace SharpAbp.Abp.Dapper.PostgreSql
{
    [DependsOn(typeof(SharpAbpDapperModule))]
    public class SharpAbpDapperPostgreSqlModule : AbpModule
    {
        public override void PreConfigureServices(ServiceConfigurationContext context)
        {
            AsyncHelper.RunSync(() => PreConfigureServicesAsync(context));
        }

        public override Task PreConfigureServicesAsync(ServiceConfigurationContext context)
        {
            PreConfigure<SharpAbpDapperOptions>(options =>
            {
                options.TypeMappings.Add(new PostgreSqlDateTimeOffsetTypeMapping());
                options.TypeMappings.Add(new PostgreSqlNumericTypeMapping<sbyte>(DbType.Int16, value => (short)value));
                options.TypeMappings.Add(new PostgreSqlNumericTypeMapping<ushort>(DbType.Int32, value => (int)value));
                options.TypeMappings.Add(new PostgreSqlNumericTypeMapping<uint>(DbType.Int64, value => (long)value));
                options.TypeMappings.Add(new PostgreSqlNumericTypeMapping<ulong>(DbType.Decimal, value => (decimal)value));
            });

            return Task.CompletedTask;
        }
    }
}

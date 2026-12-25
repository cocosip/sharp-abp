using SharpAbp.Abp.Data.SqlBuilder;
using Volo.Abp.Modularity;

namespace SharpAbp.Abp.Data.SqlBuilder.Kingbase
{
    [DependsOn(typeof(AbpDataSqlBuilderModule))]
    public class AbpDataSqlBuilderKingbaseModule : AbpModule
    {
    }
}

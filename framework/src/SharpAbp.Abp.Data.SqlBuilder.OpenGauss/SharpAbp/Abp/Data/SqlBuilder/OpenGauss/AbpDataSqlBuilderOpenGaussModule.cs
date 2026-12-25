using SharpAbp.Abp.Data.SqlBuilder;
using Volo.Abp.Modularity;

namespace SharpAbp.Abp.Data.SqlBuilder.OpenGauss
{
    [DependsOn(typeof(AbpDataSqlBuilderModule))]
    public class AbpDataSqlBuilderOpenGaussModule : AbpModule
    {
    }
}

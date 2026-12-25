using System.Data;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    public interface IOpenGaussDatabaseModeDetector : Volo.Abp.DependencyInjection.ITransientDependency
    {
        OpenGaussDatabaseMode DetectMode(IDbConnection dbConnection);
    }
}


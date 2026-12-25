using System.Data;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    public interface IKingbaseDatabaseModeDetector : Volo.Abp.DependencyInjection.ITransientDependency
    {
        KingbaseDatabaseMode DetectMode(IDbConnection dbConnection);
    }
}


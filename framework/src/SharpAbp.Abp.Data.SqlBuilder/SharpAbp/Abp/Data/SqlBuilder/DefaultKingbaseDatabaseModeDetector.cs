using System.Data;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    public class DefaultKingbaseDatabaseModeDetector : IKingbaseDatabaseModeDetector
    {
        public KingbaseDatabaseMode DetectMode(IDbConnection dbConnection)
        {
            return KingbaseDatabaseMode.PostgreSql;
        }
    }
}

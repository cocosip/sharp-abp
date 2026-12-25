using System.Data;
using KingbaseConnector;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.Data.SqlBuilder.Kingbase
{
    public class KingbaseDatabaseModeDetector : IKingbaseDatabaseModeDetector, ITransientDependency
    {
        public KingbaseDatabaseMode DetectMode(IDbConnection dbConnection)
        {
            if (dbConnection is KingbaseConnection conn)
            {
                try
                {
                    var builder = new KingbaseConnectionStringBuilder(conn.ConnectionString);
                    return builder.CompatibilityMode switch
                    {
                        KingbaseCompatibilityMode.Oracle => KingbaseDatabaseMode.Oracle,
                        KingbaseCompatibilityMode.MySql => KingbaseDatabaseMode.MySql,
                        KingbaseCompatibilityMode.SqlServer => KingbaseDatabaseMode.SqlServer,
                        _ => KingbaseDatabaseMode.PostgreSql
                    };
                }
                catch
                {
                    return KingbaseDatabaseMode.PostgreSql;
                }
            }
            return KingbaseDatabaseMode.PostgreSql;
        }
    }
}


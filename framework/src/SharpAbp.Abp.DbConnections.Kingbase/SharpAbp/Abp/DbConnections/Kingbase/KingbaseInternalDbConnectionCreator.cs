using System.Data;
using KingbaseConnector;
using SharpAbp.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.DbConnections.Kingbase
{
    [ExposeKeyedService<IInternalDbConnectionCreator>(DatabaseProvider.Kingbase)]
    public class KingbaseInternalDbConnectionCreator : IInternalDbConnectionCreator, ITransientDependency
    {
        public DatabaseProvider DatabaseProvider => DatabaseProvider.Kingbase;

        public virtual IDbConnection Create(DbConnectionInfo dbConnectionInfo)
        {
            return new KingbaseConnection(dbConnectionInfo.ConnectionString!);
        }
    }
}

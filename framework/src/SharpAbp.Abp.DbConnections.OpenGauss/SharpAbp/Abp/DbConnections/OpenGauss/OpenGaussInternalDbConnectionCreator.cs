using System.Data;
using OpenGaussConnector;
using SharpAbp.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.DbConnections.OpenGauss
{
    [ExposeKeyedService<IInternalDbConnectionCreator>(DatabaseProvider.OpenGauss)]
    public class OpenGaussInternalDbConnectionCreator : IInternalDbConnectionCreator, ITransientDependency
    {
        public DatabaseProvider DatabaseProvider => DatabaseProvider.OpenGauss;

        public virtual IDbConnection Create(DbConnectionInfo dbConnectionInfo)
        {
            return new OpenGaussConnection(dbConnectionInfo.ConnectionString);
        }
    }
}

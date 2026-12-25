using System.Data;
using OpenGaussConnector;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.Data.SqlBuilder.OpenGauss
{
    public class OpenGaussDatabaseModeDetector : IOpenGaussDatabaseModeDetector, ITransientDependency
    {
        public OpenGaussDatabaseMode DetectMode(IDbConnection dbConnection)
        {
            if (dbConnection is OpenGaussConnection { CompatibilityMode: { } mode })
            {
                return mode switch
                {
                    OpenGaussConnector.OpenGaussCompatibilityMode.PG => OpenGaussDatabaseMode.PG,
                    OpenGaussConnector.OpenGaussCompatibilityMode.A => OpenGaussDatabaseMode.A,
                    OpenGaussConnector.OpenGaussCompatibilityMode.B => OpenGaussDatabaseMode.B,
                    OpenGaussConnector.OpenGaussCompatibilityMode.C => OpenGaussDatabaseMode.C,
                    OpenGaussConnector.OpenGaussCompatibilityMode.D => OpenGaussDatabaseMode.D,
                    _ => OpenGaussDatabaseMode.PG
                };
            }
            return OpenGaussDatabaseMode.PG;
        }
    }
}


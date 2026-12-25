using System.Data;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    public class DefaultOpenGaussDatabaseModeDetector : IOpenGaussDatabaseModeDetector
    {
        public OpenGaussDatabaseMode DetectMode(IDbConnection dbConnection)
        {
            return OpenGaussDatabaseMode.PG;
        }
    }
}

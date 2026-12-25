using System;
using System.Data;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    /// <summary>
    /// Database dialect adapter for OpenGauss database.
    /// OpenGauss supports PG/A/B/C/D compatibility modes; identifiers use double quotes
    /// in all modes except B mode, which uses backticks.
    /// </summary>
    [ExposeKeyedService<IDatabaseDialectAdapter>(DatabaseProvider.OpenGauss)]
    public class OpenGaussDialectAdapter : IDatabaseDialectAdapter, ITransientDependency
    {
        protected IOpenGaussDatabaseModeDetector ModeDetector { get; }

        public OpenGaussDialectAdapter(IOpenGaussDatabaseModeDetector modeDetector)
        {
            ModeDetector = modeDetector;
        }

        public virtual DatabaseProvider DatabaseProvider => DatabaseProvider.OpenGauss;

        public virtual string? NormalizeTableName(IDbConnection dbConnection, string? dbSchema, string? dbTablePrefix, string? tableName)
        {
            if (tableName.IsNullOrWhiteSpace())
                return tableName;

            var actualSchema = dbSchema;
            var actualTableName = tableName;

            if (tableName.Contains(".") && dbSchema.IsNullOrWhiteSpace())
            {
                var parts = tableName.Split(['.'], 2);
                if (parts.Length == 2)
                {
                    actualSchema = parts[0];
                    actualTableName = parts[1];
                }
            }

            var finalTableName = actualTableName;
            if (!dbTablePrefix.IsNullOrWhiteSpace() && !actualTableName.StartsWith(dbTablePrefix, StringComparison.OrdinalIgnoreCase))
            {
                finalTableName = $"{dbTablePrefix}{actualTableName}";
            }

            var mode = ModeDetector.DetectMode(dbConnection);
            var quote = mode == OpenGaussDatabaseMode.B ? "`" : "\"";
            if (!actualSchema.IsNullOrWhiteSpace())
            {
                return $"{quote}{actualSchema}{quote}.{quote}{finalTableName}{quote}";
            }
            else
            {
                return $"{quote}{finalTableName}{quote}";
            }
        }

        public virtual string? NormalizeColumnName(IDbConnection dbConnection, string? columnName)
        {
            if (columnName.IsNullOrWhiteSpace())
                return columnName;

            var mode = ModeDetector.DetectMode(dbConnection);
            var quote = mode == OpenGaussDatabaseMode.B ? "`" : "\"";
            return $"{quote}{columnName}{quote}";
        }

        public virtual string? NormalizeParameterName(IDbConnection dbConnection, string? parameterName)
        {
            if (parameterName.IsNullOrWhiteSpace())
                return parameterName;

            return parameterName.StartsWith("@") ? parameterName : $"@{parameterName}";
        }
    }
}

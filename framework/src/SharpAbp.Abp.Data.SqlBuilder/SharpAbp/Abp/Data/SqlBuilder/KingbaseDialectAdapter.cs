using System;
using System.Data;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    /// <summary>
    /// Database dialect adapter for Kingbase database.
    /// Kingbase supports PostgreSQL/Oracle/MySQL/SQL Server compatibility modes; identifiers
    /// are quoted according to the mode of the given connection.
    /// </summary>
    [ExposeKeyedService<IDatabaseDialectAdapter>(DatabaseProvider.Kingbase)]
    public class KingbaseDialectAdapter : IDatabaseDialectAdapter, ITransientDependency
    {
        protected IKingbaseDatabaseModeDetector ModeDetector { get; }

        public KingbaseDialectAdapter(IKingbaseDatabaseModeDetector modeDetector)
        {
            ModeDetector = modeDetector;
        }

        public virtual DatabaseProvider DatabaseProvider => DatabaseProvider.Kingbase;

        private (string open, string close) GetQuotes(IDbConnection dbConnection)
        {
            var mode = ModeDetector.DetectMode(dbConnection);
            return mode switch
            {
                KingbaseDatabaseMode.MySql => ("`", "`"),
                KingbaseDatabaseMode.SqlServer => ("[", "]"),
                _ => ("\"", "\"")
            };
        }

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

            var (o, c) = GetQuotes(dbConnection);
            if (!actualSchema.IsNullOrWhiteSpace())
            {
                return $"{o}{actualSchema}{c}.{o}{finalTableName}{c}";
            }
            else
            {
                return $"{o}{finalTableName}{c}";
            }
        }

        public virtual string? NormalizeColumnName(IDbConnection dbConnection, string? columnName)
        {
            if (columnName.IsNullOrWhiteSpace())
                return columnName;

            var (o, c) = GetQuotes(dbConnection);
            return $"{o}{columnName}{c}";
        }

        public virtual string? NormalizeParameterName(IDbConnection dbConnection, string? parameterName)
        {
            if (parameterName.IsNullOrWhiteSpace())
                return parameterName;

            var mode = ModeDetector.DetectMode(dbConnection);
            if (mode == KingbaseDatabaseMode.SqlServer)
            {
                return parameterName.StartsWith("@") ? parameterName : $"@{parameterName}";
            }
            if (mode == KingbaseDatabaseMode.Oracle)
            {
                return parameterName.StartsWith(":") ? parameterName : $":{parameterName}";
            }
            return parameterName.StartsWith("@") ? parameterName : $"@{parameterName}";
        }
    }
}

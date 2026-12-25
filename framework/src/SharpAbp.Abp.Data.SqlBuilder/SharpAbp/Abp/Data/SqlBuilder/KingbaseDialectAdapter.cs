using System;
using System.Data;
using Volo.Abp.DependencyInjection;

namespace SharpAbp.Abp.Data.SqlBuilder
{
    /// <summary>
    /// Database dialect adapter for Kingbase database.
    /// Kingbase is PostgreSQL-compatible by default; identifiers use double quotes.
    /// </summary>
    [ExposeKeyedService<IDatabaseDialectAdapter>(DatabaseProvider.Kingbase)]
    public class KingbaseDialectAdapter : IDatabaseDialectAdapter, ITransientDependency
    {
        public virtual DatabaseProvider DatabaseProvider => DatabaseProvider.Kingbase;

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

            if (!actualSchema.IsNullOrWhiteSpace())
            {
                return $"\"{actualSchema}\".\"{finalTableName}\"";
            }
            else
            {
                return $"\"{finalTableName}\"";
            }
        }

        public virtual string? NormalizeColumnName(IDbConnection dbConnection, string? columnName)
        {
            if (columnName.IsNullOrWhiteSpace())
                return columnName;

            return $"\"{columnName}\"";
        }

        public virtual string? NormalizeParameterName(IDbConnection dbConnection, string? parameterName)
        {
            if (parameterName.IsNullOrWhiteSpace())
                return parameterName;

            return parameterName.StartsWith("@") ? parameterName : $"@{parameterName}";
        }
    }
}

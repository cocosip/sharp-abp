using System;
using System.Data;
using Npgsql;
using NpgsqlTypes;

namespace SharpAbp.Abp.Dapper.PostgreSql
{
    /// <summary>
    /// Writes <see cref="DateTimeOffset"/> as PostgreSQL <c>timestamptz</c>. Npgsql only accepts UTC offsets, so
    /// writes are normalized to UTC. Reading is handled by <see cref="DateTimeOffsetTypeMapping"/>.
    /// </summary>
    public sealed class PostgreSqlDateTimeOffsetTypeMapping : DapperTypeMapping<DateTimeOffset>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is NpgsqlParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            var npgsqlParameter = (NpgsqlParameter)parameter;
            npgsqlParameter.NpgsqlDbType = NpgsqlDbType.TimestampTz;
            npgsqlParameter.Value = value.UtcDateTime;
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var npgsqlParameter = (NpgsqlParameter)parameter;
            npgsqlParameter.NpgsqlDbType = NpgsqlDbType.TimestampTz;
            npgsqlParameter.Value = DBNull.Value;
        }

        public override DateTimeOffset Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(PostgreSqlDateTimeOffsetTypeMapping)}' only writes parameters; " +
                $"'{nameof(DateTimeOffsetTypeMapping)}' parses them.");
        }
    }
}

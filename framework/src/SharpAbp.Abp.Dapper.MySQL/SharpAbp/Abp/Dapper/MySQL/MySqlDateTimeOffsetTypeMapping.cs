using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace SharpAbp.Abp.Dapper.MySQL
{
    /// <summary>
    /// Writes <see cref="DateTimeOffset"/> to a MySQL <c>DATETIME</c>. MySQL has no offset-preserving timestamp
    /// type, so the local wall-clock time is stored without an offset and read back with the local offset. Writers
    /// and readers must run in the same local time zone with the same DST rules. Use <c>DATETIME</c> columns, not
    /// <c>TIMESTAMP</c>, because the server rewrites <c>TIMESTAMP</c> to the session time zone.
    /// </summary>
    public sealed class MySqlDateTimeOffsetTypeMapping : DapperTypeMapping<DateTimeOffset>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is MySqlParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            var mySqlParameter = (MySqlParameter)parameter;
            mySqlParameter.MySqlDbType = MySqlDbType.DateTime;
            mySqlParameter.Value = DateTime.SpecifyKind(value.ToLocalTime().DateTime, DateTimeKind.Unspecified);
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var mySqlParameter = (MySqlParameter)parameter;
            mySqlParameter.MySqlDbType = MySqlDbType.DateTime;
            mySqlParameter.Value = DBNull.Value;
        }

        public override DateTimeOffset Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(MySqlDateTimeOffsetTypeMapping)}' only writes parameters; " +
                $"'{nameof(DateTimeOffsetTypeMapping)}' parses them.");
        }
    }
}

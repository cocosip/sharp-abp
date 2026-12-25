using System;
using System.Data;
using OceanBaseConnector;

namespace SharpAbp.Abp.Dapper.OceanBase
{
    /// <summary>
    /// Writes <see cref="DateTimeOffset"/> to a MySQL-mode <c>DATETIME</c>. MySQL tenants have no offset-preserving
    /// timestamp type, so the local wall-clock time is stored without an offset and read back with the local
    /// offset. Writers and readers must run in the same local time zone with the same DST rules. Use <c>DATETIME</c>
    /// columns, not <c>TIMESTAMP</c>, because the server rewrites <c>TIMESTAMP</c> to the session time zone.
    /// </summary>
    public sealed class OceanBaseMySqlDateTimeOffsetTypeMapping : DapperTypeMapping<DateTimeOffset>
    {
        public override bool CanSetValue(IDbDataParameter parameter) =>
            parameter is OceanBaseParameter { CompatibilityMode: OceanBaseCompatibilityMode.MySql };

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            var oceanBaseParameter = (OceanBaseParameter)parameter;
            oceanBaseParameter.OceanBaseDbType = OceanBaseDbType.DateTime;
            oceanBaseParameter.Value = DateTime.SpecifyKind(value.ToLocalTime().DateTime, DateTimeKind.Unspecified);
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var oceanBaseParameter = (OceanBaseParameter)parameter;
            oceanBaseParameter.OceanBaseDbType = OceanBaseDbType.DateTime;
            oceanBaseParameter.Value = DBNull.Value;
        }

        public override DateTimeOffset Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(OceanBaseMySqlDateTimeOffsetTypeMapping)}' only writes parameters; " +
                $"'{nameof(DateTimeOffsetTypeMapping)}' parses them.");
        }
    }
}

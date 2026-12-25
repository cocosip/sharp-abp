using System;
using System.Data;
using KingbaseConnector;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    /// <summary>
    /// Selects the Kingbase timestamp parameter type from the <see cref="DateTime.Kind"/> and provides an explicit
    /// type for null values, which the provider otherwise rejects.
    /// </summary>
    public sealed class KingbaseDateTimeTypeMapping : DapperTypeMapping<DateTime>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is KingbaseParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, DateTime value)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            if (value.Kind == DateTimeKind.Unspecified)
            {
                kingbaseParameter.KingbaseDbType = KingbaseDbType.Timestamp;
                kingbaseParameter.Value = value;
                return;
            }

            kingbaseParameter.KingbaseDbType = KingbaseDbType.TimestampTz;
            kingbaseParameter.Value = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Timestamp;
            kingbaseParameter.Value = DBNull.Value;
        }

        public override DateTime Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(KingbaseDateTimeTypeMapping)}' only writes parameters; Dapper reads DateTime values directly.");
        }
    }
}

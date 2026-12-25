using System;
using System.Data;
using GaussDB;
using GaussDBTypes;

namespace SharpAbp.Abp.Dapper.GaussDB
{
    /// <summary>
    /// Writes <see cref="DateTimeOffset"/> as a GaussDB <c>timestamptz</c>. The provider only accepts UTC offsets,
    /// so writes are normalized to UTC. Reading is handled by <see cref="DateTimeOffsetTypeMapping"/>.
    /// </summary>
    public sealed class GaussDBDateTimeOffsetTypeMapping : DapperTypeMapping<DateTimeOffset>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is GaussDBParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            var gaussDbParameter = (GaussDBParameter)parameter;
            gaussDbParameter.GaussDBDbType = GaussDBDbType.TimestampTz;
            gaussDbParameter.Value = value.UtcDateTime;
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var gaussDbParameter = (GaussDBParameter)parameter;
            gaussDbParameter.GaussDBDbType = GaussDBDbType.TimestampTz;
            gaussDbParameter.Value = DBNull.Value;
        }

        public override DateTimeOffset Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(GaussDBDateTimeOffsetTypeMapping)}' only writes parameters; " +
                $"'{nameof(DateTimeOffsetTypeMapping)}' parses them.");
        }
    }
}

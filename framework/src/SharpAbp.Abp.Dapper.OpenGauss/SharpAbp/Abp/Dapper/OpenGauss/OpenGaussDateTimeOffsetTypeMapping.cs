using System;
using System.Data;
using OpenGaussConnector;
using OpenGaussConnector.Types;

namespace SharpAbp.Abp.Dapper.OpenGauss
{
    /// <summary>
    /// Writes <see cref="DateTimeOffset"/> as an openGauss <c>timestamptz</c>. The provider only accepts UTC
    /// offsets, so writes are normalized to UTC. Reading is handled by <see cref="DateTimeOffsetTypeMapping"/>.
    /// </summary>
    public sealed class OpenGaussDateTimeOffsetTypeMapping : DapperTypeMapping<DateTimeOffset>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is OpenGaussParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            var openGaussParameter = (OpenGaussParameter)parameter;
            openGaussParameter.OpenGaussDbType = OpenGaussDbType.TimestampTz;
            openGaussParameter.Value = value.UtcDateTime;
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var openGaussParameter = (OpenGaussParameter)parameter;
            openGaussParameter.OpenGaussDbType = OpenGaussDbType.TimestampTz;
            openGaussParameter.Value = DBNull.Value;
        }

        public override DateTimeOffset Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(OpenGaussDateTimeOffsetTypeMapping)}' only writes parameters; " +
                $"'{nameof(DateTimeOffsetTypeMapping)}' parses them.");
        }
    }
}

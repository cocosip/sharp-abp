using System;
using System.Data;
using OceanBaseConnector;

namespace SharpAbp.Abp.Dapper.OceanBase
{
    /// <summary>
    /// Writes a <see cref="char"/> as a one-character string. The driver rejects CLR <see cref="char"/> parameter
    /// values declared with a fixed-length string <see cref="DbType"/>. Reading is handled by
    /// Dapper's default reader.
    /// </summary>
    public sealed class OceanBaseCharTypeMapping : DapperTypeMapping<char>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is OceanBaseParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, char value)
        {
            parameter.DbType = DbType.StringFixedLength;
            parameter.Size = 1;
            parameter.Value = value.ToString();
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            parameter.DbType = DbType.StringFixedLength;
            parameter.Size = 1;
            parameter.Value = DBNull.Value;
        }

        public override char Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(OceanBaseCharTypeMapping)}' only writes parameters; " +
                "Dapper parses character values by default.");
        }
    }
}

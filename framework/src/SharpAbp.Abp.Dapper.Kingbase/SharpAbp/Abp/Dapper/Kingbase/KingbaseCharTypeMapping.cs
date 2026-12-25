using System;
using System.Data;
using KingbaseConnector;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    /// <summary>
    /// Writes a <see cref="char"/> as a one-character string. The Kingbase provider requires the exact CLR string
    /// type for character parameters. Dapper converts the returned one-character string.
    /// </summary>
    public sealed class KingbaseCharTypeMapping : DapperTypeMapping<char>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is KingbaseParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, char value)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Char;
            kingbaseParameter.Value = value.ToString();
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Char;
            kingbaseParameter.Value = DBNull.Value;
        }

        public override char Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(KingbaseCharTypeMapping)}' only writes parameters; " +
                "Dapper parses character values by default.");
        }
    }
}

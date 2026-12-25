using System;
using System.Data;
using KingbaseConnector;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    /// <summary>
    /// Binds <see cref="ushort"/> through a Kingbase integer parameter because the provider has no unsigned type.
    /// </summary>
    internal sealed class KingbaseUInt16TypeMapping : DapperTypeMapping<ushort>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is KingbaseParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, ushort value)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Integer;
            kingbaseParameter.Value = (int)value;
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Integer;
            kingbaseParameter.Value = DBNull.Value;
        }

        public override ushort Parse(object value)
        {
            throw new NotSupportedException(
                $"'{nameof(KingbaseUInt16TypeMapping)}' only writes parameters; Dapper reads ushort by default.");
        }
    }
}

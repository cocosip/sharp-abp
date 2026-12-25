using System;
using System.Data;
using KingbaseConnector;
using SharpAbp.Abp.Dapper;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    /// <summary>
    /// Reads and writes <see cref="KingbaseInterval"/> values as <see cref="TimeSpan"/>. The driver infers
    /// <see cref="KingbaseDbType.Interval"/> for non-null values, but a null value needs an explicit parameter type.
    /// </summary>
    public sealed class KingbaseIntervalTypeMapping : DapperTypeMapping<TimeSpan>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is KingbaseParameter;

        public override bool CanParse(object? value) => value is KingbaseInterval;

        public override void SetValue(IDbDataParameter parameter, TimeSpan value)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Interval;
            kingbaseParameter.Value = value;
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var kingbaseParameter = (KingbaseParameter)parameter;
            kingbaseParameter.KingbaseDbType = KingbaseDbType.Interval;
            kingbaseParameter.Value = DBNull.Value;
        }

        public override TimeSpan Parse(object value) => ((KingbaseInterval)value).ToTimeSpan();
    }
}

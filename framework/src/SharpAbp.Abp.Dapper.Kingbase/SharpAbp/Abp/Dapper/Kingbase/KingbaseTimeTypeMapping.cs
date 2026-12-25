using System;
using System.Data;
using KingbaseConnector;
using SharpAbp.Abp.Dapper;

namespace SharpAbp.Abp.Dapper.Kingbase
{
    /// <summary>
    /// Reads <see cref="KingbaseTimeTz"/> values into <see cref="TimeSpan"/>.
    /// </summary>
    public sealed class KingbaseTimeTypeMapping : DapperTypeMapping<TimeSpan>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => false;

        public override bool CanParse(object? value) => value is KingbaseTimeTz;

        public override void SetValue(IDbDataParameter parameter, TimeSpan value)
            => throw new NotSupportedException();

        public override TimeSpan Parse(object value) => ((KingbaseTimeTz)value).Time;
    }
}


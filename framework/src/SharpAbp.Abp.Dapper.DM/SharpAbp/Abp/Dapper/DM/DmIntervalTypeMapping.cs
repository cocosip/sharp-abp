using System;
using System.Data;
using Dm;
using SharpAbp.Abp.Dapper;

namespace SharpAbp.Abp.Dapper.DM
{
    public sealed class DmIntervalTypeMapping : DapperTypeMapping<TimeSpan>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => false;

        public override bool CanParse(object? value) => value is Dm.DmIntervalDT;

        public override void SetValue(IDbDataParameter parameter, TimeSpan value)
            => throw new NotSupportedException();

        public override TimeSpan Parse(object value)
        {
            var iv = (Dm.DmIntervalDT)value;
            return new TimeSpan(iv.days, iv.hours, iv.minutes, iv.seconds)
                + TimeSpan.FromTicks((long)iv.fraction * 10);
        }
    }
}


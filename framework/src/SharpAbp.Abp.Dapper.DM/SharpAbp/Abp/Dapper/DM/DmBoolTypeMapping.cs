using System;
using System.Data;
using Dm;
using SharpAbp.Abp.Dapper;

namespace SharpAbp.Abp.Dapper.DM
{
    public sealed class DmBoolTypeMapping : DapperTypeMapping<bool>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => parameter is DmParameter;

        public override bool CanParse(object? value) => value is int or long or short or decimal;

        public override void SetValue(IDbDataParameter parameter, bool value)
        {
            var p = (DmParameter)parameter;
            p.Value = value ? 1 : 0;
        }

        public override bool Parse(object value) => Convert.ToInt32(value) != 0;
    }
}


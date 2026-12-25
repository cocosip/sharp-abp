using System;
using System.Data;
using OceanBaseConnector;

namespace SharpAbp.Abp.Dapper.OceanBase
{
    /// <summary>
    /// Maps <see cref="TimeSpan"/> to Oracle-mode <c>INTERVAL DAY TO SECOND</c>. The driver requires an explicit
    /// interval parameter for Oracle mode; MySQL-mode <c>TIME</c> values are bound by the driver directly.
    /// </summary>
    public sealed class OceanBaseIntervalTypeMapping : DapperTypeMapping<TimeSpan>
    {
        public override bool CanSetValue(IDbDataParameter parameter) =>
            parameter is OceanBaseParameter { CompatibilityMode: OceanBaseCompatibilityMode.Oracle };

        public override bool CanParse(object? value) => value is OceanBaseIntervalDayToSecond;

        public override void SetValue(IDbDataParameter parameter, TimeSpan value)
        {
            var oceanBaseParameter = (OceanBaseParameter)parameter;
            oceanBaseParameter.OceanBaseDbType = OceanBaseDbType.IntervalDayToSecond;
            oceanBaseParameter.Value = ToProviderValue(value);
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            var oceanBaseParameter = (OceanBaseParameter)parameter;
            oceanBaseParameter.OceanBaseDbType = OceanBaseDbType.IntervalDayToSecond;
            oceanBaseParameter.Value = DBNull.Value;
        }

        public override TimeSpan Parse(object value) => ((OceanBaseIntervalDayToSecond)value).ToTimeSpan();

        private static OceanBaseIntervalDayToSecond ToProviderValue(TimeSpan value)
        {
            var ticks = value.Ticks;
            var isNegative = ticks < 0;
            var absoluteTicks = isNegative ? (ulong)(-(ticks + 1)) + 1 : (ulong)ticks;
            var days = (int)(absoluteTicks / TimeSpan.TicksPerDay);
            var dayTicks = absoluteTicks % TimeSpan.TicksPerDay;
            var hours = (int)(dayTicks / TimeSpan.TicksPerHour);
            var hourTicks = dayTicks % TimeSpan.TicksPerHour;
            var minutes = (int)(hourTicks / TimeSpan.TicksPerMinute);
            var minuteTicks = hourTicks % TimeSpan.TicksPerMinute;
            var seconds = (int)(minuteTicks / TimeSpan.TicksPerSecond);
            var nanosecond = (int)(minuteTicks % TimeSpan.TicksPerSecond * 100);

            return new OceanBaseIntervalDayToSecond(
                isNegative, days, hours, minutes, seconds, nanosecond);
        }
    }
}

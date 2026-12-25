using System;
using KingbaseConnector;
using SharpAbp.Abp.Dapper.Kingbase;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    public sealed class KingbaseTypeMappingTests
    {
        [Fact]
        public void Interval_Mapping_Should_Write_And_Read_TimeSpans()
        {
            var mapping = new KingbaseIntervalTypeMapping();
            var parameter = new KingbaseParameter();
            var value = new TimeSpan(1, 2, 3, 4, 123).Add(TimeSpan.FromTicks(4560));

            mapping.SetValue(parameter, value);

            Assert.True(mapping.CanSetValue(parameter));
            Assert.False(mapping.CanSetValue(new TestDbParameter()));
            Assert.Equal(KingbaseDbType.Interval, parameter.KingbaseDbType);
            Assert.Equal(value, parameter.Value);
            Assert.True(mapping.CanParse(KingbaseInterval.FromTimeSpan(value)));
            Assert.Equal(value, mapping.Parse(KingbaseInterval.FromTimeSpan(value)));
        }

        [Fact]
        public void Interval_Mapping_Should_Write_Typed_Null()
        {
            IDapperTypeMapping mapping = new KingbaseIntervalTypeMapping();
            var parameter = new KingbaseParameter();

            mapping.SetValue(parameter, null);

            Assert.Equal(KingbaseDbType.Interval, parameter.KingbaseDbType);
            Assert.Equal(DBNull.Value, parameter.Value);
        }

        [Fact]
        public void Time_Mapping_Should_Read_The_Wall_Clock_From_TimeTz()
        {
            var mapping = new KingbaseTimeTypeMapping();
            var value = new TimeSpan(0, 12, 34, 56).Add(TimeSpan.FromTicks(1234560));
            var timeTz = new KingbaseTimeTz(value, TimeSpan.FromHours(8));

            Assert.False(mapping.CanSetValue(new KingbaseParameter()));
            Assert.True(mapping.CanParse(timeTz));
            Assert.False(mapping.CanParse(value));
            Assert.Equal(value, mapping.Parse(timeTz));
        }

        [Fact]
        public void Char_Mapping_Should_Bind_A_String_And_Parse_One_Character()
        {
            var mapping = new KingbaseCharTypeMapping();
            var parameter = new KingbaseParameter();

            mapping.SetValue(parameter, 'Z');

            Assert.Equal(KingbaseDbType.Char, parameter.KingbaseDbType);
            Assert.Equal("Z", parameter.Value);
            Assert.False(mapping.CanParse("Z"));
            Assert.Throws<NotSupportedException>(() => mapping.Parse("Z"));
        }

        [Fact]
        public void DateTime_Mapping_Should_Select_Timestamp_From_Kind_And_Type_Null()
        {
            var mapping = new KingbaseDateTimeTypeMapping();
            var unspecifiedParameter = new KingbaseParameter();
            var utcParameter = new KingbaseParameter();
            var localParameter = new KingbaseParameter();
            var nullParameter = new KingbaseParameter();

            var utc = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            mapping.SetValue(unspecifiedParameter, new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Unspecified));
            mapping.SetValue(utcParameter, utc);
            mapping.SetValue(localParameter, utc.ToLocalTime());
            ((IDapperTypeMapping)mapping).SetValue(nullParameter, null);

            Assert.Equal(KingbaseDbType.Timestamp, unspecifiedParameter.KingbaseDbType);
            Assert.Equal(KingbaseDbType.TimestampTz, utcParameter.KingbaseDbType);
            Assert.Equal(KingbaseDbType.TimestampTz, localParameter.KingbaseDbType);
            var convertedLocal = Assert.IsType<DateTime>(localParameter.Value);
            Assert.Equal(DateTimeKind.Utc, convertedLocal.Kind);
            Assert.Equal(utc.Ticks, convertedLocal.Ticks);
            Assert.Equal(KingbaseDbType.Timestamp, nullParameter.KingbaseDbType);
            Assert.Equal(DBNull.Value, nullParameter.Value);
            Assert.False(mapping.CanParse(DateTime.UtcNow));
        }
    }
}

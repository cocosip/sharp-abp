using System;
using System.Data;
using OceanBaseConnector;
using SharpAbp.Abp.Dapper.OceanBase;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    public sealed class OceanBaseAdditionalTypeMappingTests
    {
        [Theory]
        [MemberData(nameof(TimeSpanValues))]
        public void Interval_Mapping_Should_RoundTrip_TimeSpans(TimeSpan value)
        {
            var mapping = new OceanBaseIntervalTypeMapping();
            var parameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle);

            mapping.SetValue(parameter, value);

            Assert.True(mapping.CanSetValue(parameter));
            Assert.False(mapping.CanSetValue(OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql)));
            Assert.Equal(OceanBaseDbType.IntervalDayToSecond, parameter.OceanBaseDbType);
            var providerValue = Assert.IsType<OceanBaseIntervalDayToSecond>(parameter.Value);
            Assert.True(mapping.CanParse(providerValue));
            Assert.Equal(value, mapping.Parse(providerValue));
        }

        public static TheoryData<TimeSpan> TimeSpanValues => new()
        {
            TimeSpan.Zero,
            new TimeSpan(1, 2, 3, 4, 123).Add(TimeSpan.FromTicks(4560)),
            -new TimeSpan(0, 5, 6, 7, 89).Add(TimeSpan.FromTicks(8760)),
            TimeSpan.MinValue,
            TimeSpan.MaxValue
        };

        [Fact]
        public void Interval_Mapping_Should_Write_Typed_Null()
        {
            IDapperTypeMapping mapping = new OceanBaseIntervalTypeMapping();
            var parameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle);

            mapping.SetValue(parameter, null);

            Assert.Equal(OceanBaseDbType.IntervalDayToSecond, parameter.OceanBaseDbType);
            Assert.Equal(DBNull.Value, parameter.Value);
        }

        [Fact]
        public void MySql_DateTimeOffset_Mapping_Should_Store_The_Local_Wall_Clock()
        {
            var mapping = new OceanBaseMySqlDateTimeOffsetTypeMapping();
            var parameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql);
            var value = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));

            mapping.SetValue(parameter, value);

            Assert.True(mapping.CanSetValue(parameter));
            Assert.False(mapping.CanSetValue(OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle)));
            Assert.Equal(OceanBaseDbType.DateTime, parameter.OceanBaseDbType);
            var stored = Assert.IsType<DateTime>(parameter.Value);
            Assert.Equal(DateTimeKind.Unspecified, stored.Kind);
            Assert.Equal(value.ToLocalTime().DateTime.Ticks, stored.Ticks);
            Assert.False(mapping.CanParse(stored));
            Assert.Throws<NotSupportedException>(() => mapping.Parse(stored));
        }

        [Fact]
        public void MySql_DateTimeOffset_Mapping_Should_Write_Typed_Null_And_Reject_Other_Types()
        {
            IDapperTypeMapping mapping = new OceanBaseMySqlDateTimeOffsetTypeMapping();
            var parameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql);

            mapping.SetValue(parameter, null);

            Assert.Equal(OceanBaseDbType.DateTime, parameter.OceanBaseDbType);
            Assert.Equal(DBNull.Value, parameter.Value);
            Assert.False(mapping.CanParse("not a timestamp"));
            Assert.Throws<NotSupportedException>(() => mapping.Parse(typeof(DateTimeOffset), "not a timestamp"));
        }

        [Fact]
        public void Char_Mapping_Should_Bind_A_String_And_Parse_One_Character()
        {
            var mapping = new OceanBaseCharTypeMapping();
            var parameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle);

            mapping.SetValue(parameter, 'Z');

            Assert.Equal(DbType.StringFixedLength, parameter.DbType);
            Assert.Equal(1, parameter.Size);
            Assert.Equal("Z", parameter.Value);
            Assert.False(mapping.CanParse("Z"));
            Assert.Throws<NotSupportedException>(() => mapping.Parse("Z"));
        }

        [Fact]
        public void Char_Mapping_Should_Write_Null()
        {
            IDapperTypeMapping mapping = new OceanBaseCharTypeMapping();
            var parameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql);

            mapping.SetValue(parameter, null);

            Assert.Equal(DbType.StringFixedLength, parameter.DbType);
            Assert.Equal(1, parameter.Size);
            Assert.Equal(DBNull.Value, parameter.Value);
        }
    }
}

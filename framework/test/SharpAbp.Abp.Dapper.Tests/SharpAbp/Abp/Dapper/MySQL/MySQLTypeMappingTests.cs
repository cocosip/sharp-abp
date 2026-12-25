using System;
using MySql.Data.MySqlClient;
using SharpAbp.Abp.Dapper.MySQL;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    public sealed class MySQLTypeMappingTests
    {
        [Fact]
        public void DateTimeOffset_Mapping_Should_Store_The_Local_Wall_Clock_As_DateTime()
        {
            var mapping = new MySqlDateTimeOffsetTypeMapping();
            var parameter = new MySqlParameter();
            var value = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));

            mapping.SetValue(parameter, value);

            Assert.True(mapping.CanSetValue(parameter));
            Assert.False(mapping.CanSetValue(new TestDbParameter()));
            Assert.Equal(MySqlDbType.DateTime, parameter.MySqlDbType);
            var stored = Assert.IsType<DateTime>(parameter.Value);
            Assert.Equal(DateTimeKind.Unspecified, stored.Kind);
            Assert.Equal(value.ToLocalTime().DateTime.Ticks, stored.Ticks);
            Assert.False(mapping.CanParse(value));
            Assert.Throws<NotSupportedException>(() => mapping.Parse(value));
        }

        [Fact]
        public void DateTimeOffset_Mapping_Should_Write_Typed_Null()
        {
            IDapperTypeMapping mapping = new MySqlDateTimeOffsetTypeMapping();
            var parameter = new MySqlParameter();

            mapping.SetValue(parameter, null);

            Assert.Equal(MySqlDbType.DateTime, parameter.MySqlDbType);
            Assert.Equal(DBNull.Value, parameter.Value);
        }
    }
}

using System;
using Npgsql;
using NpgsqlTypes;
using SharpAbp.Abp.Dapper.PostgreSql;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    public sealed class PostgreSqlTypeMappingTests
    {
        [Fact]
        public void DateTimeOffset_Mapping_Should_Normalize_Parameter_Value_To_Utc()
        {
            var mapping = new PostgreSqlDateTimeOffsetTypeMapping();
            var parameter = new NpgsqlParameter();
            var value = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));

            mapping.SetValue(parameter, value);

            Assert.True(mapping.CanSetValue(parameter));
            Assert.False(mapping.CanSetValue(new TestDbParameter()));
            Assert.Equal(NpgsqlDbType.TimestampTz, parameter.NpgsqlDbType);
            Assert.Equal(value.UtcDateTime, parameter.Value);
            Assert.False(mapping.CanParse(value));
            Assert.Throws<NotSupportedException>(() => mapping.Parse(value));
        }

        [Fact]
        public void Nullable_DateTimeOffset_Mapping_Should_Write_Null_Timestamptz()
        {
            IDapperTypeMapping mapping = new PostgreSqlDateTimeOffsetTypeMapping();
            var parameter = new NpgsqlParameter();

            mapping.SetValue(parameter, null);

            Assert.Equal(NpgsqlDbType.TimestampTz, parameter.NpgsqlDbType);
            Assert.Equal(DBNull.Value, parameter.Value);
        }

    }
}

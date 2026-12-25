using System;
using OpenGaussConnector;
using OpenGaussConnector.Types;
using SharpAbp.Abp.Dapper.OpenGauss;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    public sealed class OpenGaussTypeMappingTests
    {
        [Fact]
        public void DateTimeOffset_Mapping_Should_Normalize_Parameter_Value_To_Utc()
        {
            var mapping = new OpenGaussDateTimeOffsetTypeMapping();
            var parameter = new OpenGaussParameter();
            var value = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));

            mapping.SetValue(parameter, value);

            Assert.True(mapping.CanSetValue(parameter));
            Assert.False(mapping.CanSetValue(new TestDbParameter()));
            Assert.Equal(OpenGaussDbType.TimestampTz, parameter.OpenGaussDbType);
            Assert.Equal(value.UtcDateTime, parameter.Value);
            Assert.False(mapping.CanParse(value));
            Assert.Throws<NotSupportedException>(() => mapping.Parse(value));
        }

        [Fact]
        public void Nullable_DateTimeOffset_Mapping_Should_Write_Null_Timestamptz()
        {
            IDapperTypeMapping mapping = new OpenGaussDateTimeOffsetTypeMapping();
            var parameter = new OpenGaussParameter();

            mapping.SetValue(parameter, null);

            Assert.Equal(OpenGaussDbType.TimestampTz, parameter.OpenGaussDbType);
            Assert.Equal(DBNull.Value, parameter.Value);
        }

    }
}

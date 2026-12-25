using System;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    public sealed class DateTimeOffsetTypeMappingTests
    {
        [Fact]
        public void Mapping_Should_Parse_DateTimes_And_DateTimeOffsets()
        {
            var mapping = new DateTimeOffsetTypeMapping();
            var utc = new DateTime(2024, 1, 1, 19, 4, 5, DateTimeKind.Utc);
            var unspecified = DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
            var value = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));

            Assert.True(mapping.CanParse(utc));
            Assert.True(mapping.CanParse(unspecified));
            Assert.True(mapping.CanParse(value));
            Assert.False(mapping.CanParse(value.ToString("O")));
            Assert.False(mapping.CanSetValue(new TestDbParameter()));
            Assert.Equal(new DateTimeOffset(utc), mapping.Parse(utc));
            Assert.Equal(new DateTimeOffset(unspecified), mapping.Parse(unspecified));
            Assert.Equal(value, mapping.Parse(value));
            Assert.Throws<NotSupportedException>(() => mapping.Parse("not a timestamp"));
            Assert.Throws<NotSupportedException>(
                () => mapping.SetValue(new TestDbParameter(), value));
        }

        [Fact]
        public void Nullable_Mapping_Should_Return_Null_For_DBNull()
        {
            IDapperTypeMapping mapping = new DateTimeOffsetTypeMapping();

            Assert.Null(mapping.Parse(typeof(DateTimeOffset?), DBNull.Value));
            Assert.Equal(default(DateTimeOffset), mapping.Parse(typeof(DateTimeOffset), DBNull.Value));
        }
    }
}

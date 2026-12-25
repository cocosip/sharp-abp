using System;
using System.Data;

namespace SharpAbp.Abp.Dapper
{
    /// <summary>
    /// Reads <see cref="DateTimeOffset"/> values from provider <see cref="DateTime"/> and
    /// <see cref="DateTimeOffset"/> results. Dapper gives a type handler no connection context while parsing, so
    /// this common reader is registered once for every provider. A <see cref="DateTime"/> is interpreted according
    /// to its <see cref="DateTime.Kind"/>: UTC stays UTC and unspecified or local values use the local offset.
    /// Providers whose drivers reject non-UTC offsets add write-only mappings that normalize parameters.
    /// </summary>
    public sealed class DateTimeOffsetTypeMapping : DapperTypeMapping<DateTimeOffset>
    {
        public override bool CanSetValue(IDbDataParameter parameter) => false;

        public override bool CanParse(object? value) => value is DateTime or DateTimeOffset;

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            throw new NotSupportedException(
                $"'{nameof(DateTimeOffsetTypeMapping)}' only parses timestamp values; " +
                "the provider mapping or Dapper writes them.");
        }

        public override DateTimeOffset Parse(object value)
        {
            return value switch
            {
                DateTimeOffset dateTimeOffset => dateTimeOffset,
                DateTime dateTime => new DateTimeOffset(dateTime),
                _ => throw new NotSupportedException(
                    $"'{nameof(DateTimeOffsetTypeMapping)}' cannot read '{value.GetType().FullName}'.")
            };
        }
    }
}

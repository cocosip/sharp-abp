using System;
using System.Data;
using GaussDB;

namespace SharpAbp.Abp.Dapper.GaussDB
{
    /// <summary>
    /// Converts CLR integer types that the GaussDB provider cannot bind directly to a supported numeric parameter.
    /// Reading is left to Dapper's default conversion because the provider returns the wider numeric type.
    /// </summary>
    internal sealed class GaussDBNumericTypeMapping<T> : DapperTypeMapping<T> where T : struct
    {
        private readonly DbType _parameterDbType;
        private readonly Func<T, object> _convert;

        public GaussDBNumericTypeMapping(DbType parameterDbType, Func<T, object> convert)
        {
            _parameterDbType = parameterDbType;
            _convert = convert;
        }

        public override bool CanSetValue(IDbDataParameter parameter) => parameter is GaussDBParameter;

        public override bool CanParse(object? value) => false;

        public override void SetValue(IDbDataParameter parameter, T value)
        {
            parameter.DbType = _parameterDbType;
            parameter.Value = _convert(value);
        }

        public override void SetNullValue(IDbDataParameter parameter)
        {
            parameter.DbType = _parameterDbType;
            parameter.Value = DBNull.Value;
        }

        public override T Parse(object value)
        {
            throw new NotSupportedException(
                $"'{GetType().FullName}' only writes parameters; Dapper reads '{typeof(T).FullName}' by default.");
        }
    }
}

using System;
using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace SharpAbp.Abp.Dapper.Oracle
{
    /// <summary>
    /// Converts CLR integer types that Oracle Data Provider for .NET cannot bind directly to a supported
    /// <see cref="OracleParameter"/> numeric type. Reading uses Dapper's default conversion from the returned number.
    /// </summary>
    internal sealed class OracleNumericTypeMapping<T> : DapperTypeMapping<T> where T : struct
    {
        private readonly DbType _parameterDbType;
        private readonly Func<T, object> _convert;

        public OracleNumericTypeMapping(DbType parameterDbType, Func<T, object> convert)
        {
            _parameterDbType = parameterDbType;
            _convert = convert;
        }

        public override bool CanSetValue(IDbDataParameter parameter) => parameter is OracleParameter;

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

using System;
using System.Data;
using Dapper;
using GaussDB;
using GaussDBTypes;
using KingbaseConnector;
using MySql.Data.MySqlClient;
using Npgsql;
using NpgsqlTypes;
using OceanBaseConnector;
using OpenGaussConnector;
using OpenGaussConnector.Types;
using Oracle.ManagedDataAccess.Client;
using SharpAbp.Abp.Dapper.GaussDB;
using SharpAbp.Abp.Dapper.Kingbase;
using SharpAbp.Abp.Dapper.MySQL;
using SharpAbp.Abp.Dapper.OceanBase;
using SharpAbp.Abp.Dapper.OpenGauss;
using SharpAbp.Abp.Dapper.Oracle;
using SharpAbp.Abp.Dapper.PostgreSql;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Modularity;
using Volo.Abp.Testing;
using Xunit;

namespace SharpAbp.Abp.Dapper
{
    [Collection(DapperTypeHandlerCollection.Name)]
    public sealed class SharpAbpDapperModuleTests : AbpIntegratedTest<SharpAbpDapperTestModule>
    {
        protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options)
        {
            options.UseAutofac();
        }

        [Fact]
        public void Kingbase_Module_Should_Register_With_Base_Dependency_By_Itself()
        {
            using var application = AbpApplicationFactory.Create<KingbaseOnlyTestModule>();
            application.Initialize();

            var timeSpan = TimeSpan.FromHours(2);
            var handler = GetRequiredTypeHandler(typeof(TimeSpan));
            var parameter = new KingbaseParameter();
            handler.SetValue(parameter, timeSpan);
            Assert.Equal(KingbaseDbType.Interval, parameter.KingbaseDbType);
            Assert.Equal(timeSpan, parameter.Value);
            Assert.NotNull(GetRequiredTypeHandler(typeof(Guid)));
        }

        [Fact]
        public void Modules_Should_Automatically_Register_All_Provider_Mappings()
        {
            var guid = Guid.Parse("ed40e2a8-d14f-4462-9043-647e25e48936");
            var guidHandler = GetRequiredTypeHandler(typeof(Guid));
            Assert.Same(guidHandler, GetRequiredTypeHandler(typeof(Guid?)));

            var defaultGuidParameter = new TestDbParameter();
            guidHandler.SetValue(defaultGuidParameter, Guid.Empty);
            Assert.Equal(Guid.Empty, defaultGuidParameter.Value);
            Assert.Equal(DbType.Guid, defaultGuidParameter.DbType);

            var npgsqlGuidParameter = new NpgsqlParameter();
            guidHandler.SetValue(npgsqlGuidParameter, Guid.Empty);
            Assert.Equal(Guid.Empty, npgsqlGuidParameter.Value);
            Assert.Equal(NpgsqlDbType.Uuid, npgsqlGuidParameter.NpgsqlDbType);

            var gaussDbGuidParameter = new GaussDBParameter();
            guidHandler.SetValue(gaussDbGuidParameter, Guid.Empty);
            Assert.Equal(Guid.Empty, gaussDbGuidParameter.Value);
            Assert.Equal(GaussDBDbType.Uuid, gaussDbGuidParameter.GaussDBDbType);

            var oracleParameter = new OracleParameter();
            guidHandler.SetValue(oracleParameter, guid);
            Assert.Equal(guid.ToByteArray(), oracleParameter.Value);
            Assert.Equal(DbType.Binary, oracleParameter.DbType);
            Assert.Equal(16, oracleParameter.Size);

            var oceanBaseOracleParameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle);
            guidHandler.SetValue(oceanBaseOracleParameter, guid);
            Assert.Equal(DbType.Binary, oceanBaseOracleParameter.DbType);
            Assert.Equal(16, oceanBaseOracleParameter.Size);
            Assert.Equal(guid.ToByteArray(), oceanBaseOracleParameter.Value);

            var oceanBaseMySqlParameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql);
            guidHandler.SetValue(oceanBaseMySqlParameter, guid);
            Assert.Equal(DbType.String, oceanBaseMySqlParameter.DbType);
            Assert.Equal(36, oceanBaseMySqlParameter.Size);
            Assert.Equal(guid.ToString("D"), oceanBaseMySqlParameter.Value);

            Assert.Equal(guid, guidHandler.Parse(typeof(Guid), guid.ToByteArray()));
            Assert.Equal(guid, guidHandler.Parse(typeof(Guid), guid.ToString("D")));
            Assert.Null(guidHandler.Parse(typeof(Guid?), DBNull.Value));
            Assert.Equal(Guid.Empty, guidHandler.Parse(typeof(Guid), DBNull.Value));

            var dateTimeOffset = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));
            var dateTimeOffsetHandler = GetRequiredTypeHandler(typeof(DateTimeOffset));

            var npgsqlDateTimeOffsetParameter = new NpgsqlParameter();
            dateTimeOffsetHandler.SetValue(npgsqlDateTimeOffsetParameter, dateTimeOffset);
            Assert.Equal(NpgsqlDbType.TimestampTz, npgsqlDateTimeOffsetParameter.NpgsqlDbType);
            Assert.Equal(dateTimeOffset.UtcDateTime, npgsqlDateTimeOffsetParameter.Value);

            var gaussDbDateTimeOffsetParameter = new GaussDBParameter();
            dateTimeOffsetHandler.SetValue(gaussDbDateTimeOffsetParameter, dateTimeOffset);
            Assert.Equal(GaussDBDbType.TimestampTz, gaussDbDateTimeOffsetParameter.GaussDBDbType);
            Assert.Equal(dateTimeOffset.UtcDateTime, gaussDbDateTimeOffsetParameter.Value);

            var openGaussDateTimeOffsetParameter = new OpenGaussParameter();
            dateTimeOffsetHandler.SetValue(openGaussDateTimeOffsetParameter, dateTimeOffset);
            Assert.Equal(OpenGaussDbType.TimestampTz, openGaussDateTimeOffsetParameter.OpenGaussDbType);
            Assert.Equal(dateTimeOffset.UtcDateTime, openGaussDateTimeOffsetParameter.Value);

            var mySqlDateTimeOffsetParameter = new MySqlParameter();
            dateTimeOffsetHandler.SetValue(mySqlDateTimeOffsetParameter, dateTimeOffset);
            Assert.Equal(MySqlDbType.DateTime, mySqlDateTimeOffsetParameter.MySqlDbType);
            Assert.Equal(
                dateTimeOffset.ToLocalTime().DateTime,
                mySqlDateTimeOffsetParameter.Value);

            var oceanBaseMySqlDateTimeOffsetParameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql);
            dateTimeOffsetHandler.SetValue(oceanBaseMySqlDateTimeOffsetParameter, dateTimeOffset);
            Assert.Equal(OceanBaseDbType.DateTime, oceanBaseMySqlDateTimeOffsetParameter.OceanBaseDbType);
            Assert.Equal(
                dateTimeOffset.ToLocalTime().DateTime,
                oceanBaseMySqlDateTimeOffsetParameter.Value);

            var parsedDateTimeOffset = Assert.IsType<DateTimeOffset>(
                dateTimeOffsetHandler.Parse(typeof(DateTimeOffset), dateTimeOffset.UtcDateTime));
            Assert.Equal(dateTimeOffset.UtcDateTime, parsedDateTimeOffset.UtcDateTime);
            Assert.Equal(
                dateTimeOffset,
                dateTimeOffsetHandler.Parse(typeof(DateTimeOffset), new OceanBaseTimestampWithTimeZone(dateTimeOffset)));
            Assert.Equal(
                dateTimeOffset,
                dateTimeOffsetHandler.Parse(typeof(DateTimeOffset), dateTimeOffset));
            Assert.Null(dateTimeOffsetHandler.Parse(typeof(DateTimeOffset?), DBNull.Value));

            var shortHandler = GetRequiredTypeHandler(typeof(sbyte));
            foreach (var parameter in new IDbDataParameter[]
                     {
                         new NpgsqlParameter(), new OracleParameter(), new GaussDBParameter()
                     })
            {
                shortHandler.SetValue(parameter, (sbyte)-8);
                Assert.Equal(DbType.Int16, parameter.DbType);
                Assert.Equal((short)-8, parameter.Value);
                shortHandler.SetValue(parameter, null!);
                Assert.Equal(DbType.Int16, parameter.DbType);
                Assert.Equal(DBNull.Value, parameter.Value);
            }

            var uint16Handler = GetRequiredTypeHandler(typeof(ushort));
            foreach (var parameter in new IDbDataParameter[]
                     {
                         new NpgsqlParameter(), new OracleParameter(), new GaussDBParameter()
                     })
            {
                uint16Handler.SetValue(parameter, (ushort)60000);
                Assert.Equal(DbType.Int32, parameter.DbType);
                Assert.Equal(60000, parameter.Value);
                uint16Handler.SetValue(parameter, null!);
                Assert.Equal(DbType.Int32, parameter.DbType);
                Assert.Equal(DBNull.Value, parameter.Value);
            }

            var uint32Handler = GetRequiredTypeHandler(typeof(uint));
            foreach (var parameter in new IDbDataParameter[]
                     {
                         new NpgsqlParameter(), new OracleParameter(), new GaussDBParameter()
                     })
            {
                uint32Handler.SetValue(parameter, 4000000000u);
                Assert.Equal(DbType.Int64, parameter.DbType);
                Assert.Equal(4000000000L, parameter.Value);
                uint32Handler.SetValue(parameter, null!);
                Assert.Equal(DbType.Int64, parameter.DbType);
                Assert.Equal(DBNull.Value, parameter.Value);
            }

            var uint64Handler = GetRequiredTypeHandler(typeof(ulong));
            foreach (var parameter in new IDbDataParameter[]
                     {
                         new NpgsqlParameter(), new OracleParameter(), new GaussDBParameter()
                     })
            {
                uint64Handler.SetValue(parameter, ulong.MaxValue);
                Assert.Equal(DbType.Decimal, parameter.DbType);
                Assert.Equal((decimal)ulong.MaxValue, parameter.Value);
                uint64Handler.SetValue(parameter, null!);
                Assert.Equal(DbType.Decimal, parameter.DbType);
                Assert.Equal(DBNull.Value, parameter.Value);
            }

            var kingbaseUInt16Parameter = new KingbaseParameter();
            uint16Handler.SetValue(kingbaseUInt16Parameter, (ushort)60000);
            Assert.Equal(KingbaseDbType.Integer, kingbaseUInt16Parameter.KingbaseDbType);
            Assert.Equal(60000, kingbaseUInt16Parameter.Value);
            uint16Handler.SetValue(kingbaseUInt16Parameter, null!);
            Assert.Equal(KingbaseDbType.Integer, kingbaseUInt16Parameter.KingbaseDbType);
            Assert.Equal(DBNull.Value, kingbaseUInt16Parameter.Value);

            var timeSpan = new TimeSpan(1, 2, 3, 4, 123).Add(TimeSpan.FromTicks(4560));
            var timeSpanHandler = GetRequiredTypeHandler(typeof(TimeSpan));
            var kingbaseParameter = new KingbaseParameter();
            timeSpanHandler.SetValue(kingbaseParameter, timeSpan);
            Assert.Equal(KingbaseDbType.Interval, kingbaseParameter.KingbaseDbType);
            Assert.Equal(timeSpan, kingbaseParameter.Value);

            var kingbaseNullParameter = new KingbaseParameter();
            timeSpanHandler.SetValue(kingbaseNullParameter, null!);
            Assert.Equal(KingbaseDbType.Interval, kingbaseNullParameter.KingbaseDbType);
            Assert.Equal(DBNull.Value, kingbaseNullParameter.Value);

            var kingbaseInterval = KingbaseInterval.FromTimeSpan(timeSpan);
            Assert.Equal(timeSpan, timeSpanHandler.Parse(typeof(TimeSpan), kingbaseInterval));
            Assert.Equal(
                new TimeSpan(0, 12, 34, 56).Add(TimeSpan.FromTicks(1234560)),
                timeSpanHandler.Parse(typeof(TimeSpan), KingbaseTimeTz.Parse("12:34:56.123456+01:30")));

            var charHandler = GetRequiredTypeHandler(typeof(char));
            var kingbaseCharParameter = new KingbaseParameter();
            charHandler.SetValue(kingbaseCharParameter, 'Z');
            Assert.Equal(KingbaseDbType.Char, kingbaseCharParameter.KingbaseDbType);
            Assert.Equal("Z", kingbaseCharParameter.Value);
            Assert.Equal('Z', charHandler.Parse(typeof(char), "Z"));

            var oceanBaseCharParameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle);
            charHandler.SetValue(oceanBaseCharParameter, 'Z');
            Assert.Equal(DbType.StringFixedLength, oceanBaseCharParameter.DbType);
            Assert.Equal(1, oceanBaseCharParameter.Size);
            Assert.Equal("Z", oceanBaseCharParameter.Value);
            Assert.Equal('Z', charHandler.Parse(typeof(char), "Z"));

            var oceanBaseIntervalParameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.Oracle);
            timeSpanHandler.SetValue(oceanBaseIntervalParameter, timeSpan);
            Assert.Equal(OceanBaseDbType.IntervalDayToSecond, oceanBaseIntervalParameter.OceanBaseDbType);
            var oceanBaseInterval = Assert.IsType<OceanBaseIntervalDayToSecond>(oceanBaseIntervalParameter.Value);
            Assert.Equal(timeSpan, oceanBaseInterval.ToTimeSpan());
            Assert.Equal(timeSpan, timeSpanHandler.Parse(typeof(TimeSpan), oceanBaseInterval));

            var oceanBaseMySqlIntervalParameter = OceanBaseTestParameters.Create(OceanBaseCompatibilityMode.MySql);
            timeSpanHandler.SetValue(oceanBaseMySqlIntervalParameter, timeSpan);
            Assert.Equal(timeSpan, oceanBaseMySqlIntervalParameter.Value);

            var dateTimeHandler = GetRequiredTypeHandler(typeof(DateTime));
            var kingbaseDateTimeParameter = new KingbaseParameter();
            dateTimeHandler.SetValue(kingbaseDateTimeParameter, new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Unspecified));
            Assert.Equal(KingbaseDbType.Timestamp, kingbaseDateTimeParameter.KingbaseDbType);

            var kingbaseUtcDateTimeParameter = new KingbaseParameter();
            dateTimeHandler.SetValue(kingbaseUtcDateTimeParameter, new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc));
            Assert.Equal(KingbaseDbType.TimestampTz, kingbaseUtcDateTimeParameter.KingbaseDbType);

            var kingbaseNullDateTimeParameter = new KingbaseParameter();
            dateTimeHandler.SetValue(kingbaseNullDateTimeParameter, null!);
            Assert.Equal(KingbaseDbType.Timestamp, kingbaseNullDateTimeParameter.KingbaseDbType);
            Assert.Equal(DBNull.Value, kingbaseNullDateTimeParameter.Value);

            var extraPropertiesHandler = GetRequiredTypeHandler(typeof(ExtraPropertyDictionary));
            var extraProperties = Assert.IsType<ExtraPropertyDictionary>(
                extraPropertiesHandler.Parse(typeof(ExtraPropertyDictionary), DBNull.Value));
            Assert.Empty(extraProperties);
        }

#pragma warning disable CS0618
        private static SqlMapper.ITypeHandler GetRequiredTypeHandler(Type type)
        {
            SqlMapper.LookupDbType(type, "value", false, out var handler);
            return Assert.IsAssignableFrom<SqlMapper.ITypeHandler>(handler);
        }
#pragma warning restore CS0618
    }

    [DependsOn(
        typeof(SharpAbpDapperGaussDBModule),
        typeof(SharpAbpDapperKingbaseModule),
        typeof(SharpAbpDapperMySQLModule),
        typeof(SharpAbpDapperOceanBaseModule),
        typeof(SharpAbpDapperOpenGaussModule),
        typeof(SharpAbpDapperOracleModule),
        typeof(SharpAbpDapperPostgreSqlModule),
        typeof(AbpTestBaseModule),
        typeof(AbpAutofacModule))]
    public sealed class SharpAbpDapperTestModule : AbpModule
    {
    }

    [DependsOn(typeof(SharpAbpDapperKingbaseModule))]
    public sealed class KingbaseOnlyTestModule : AbpModule
    {
    }
}

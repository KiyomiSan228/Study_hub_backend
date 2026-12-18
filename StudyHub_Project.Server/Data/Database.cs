using Dapper;
using Npgsql;
using System.Data;

namespace StudyHub_Project.Server.Data;

// Один экземпляр на запрос API или на один проход фоновой службы.
public sealed class Database(NpgsqlDataSource source) : IDisposable
{
    // До начала транзакции Dapper сам открывает и закрывает соединение.
    // Это важно для проверки токена в длительных подключениях SignalR.
    public NpgsqlConnection Sql { get; } = source.CreateConnection();
    public NpgsqlTransaction? Transaction { get; private set; }

    public NpgsqlTransaction Begin()
    {
        Sql.Open();
        Transaction = Sql.BeginTransaction();
        return Transaction;
    }

    public void Dispose() => Sql.Dispose();

    public static void ConfigureMapping()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new CalendarDateHandler());
    }

    // Дата задачи не имеет времени и не должна сдвигаться при смене часового пояса.
    private sealed class CalendarDateHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object value) =>
            value is DateOnly date ? date : DateOnly.FromDateTime((DateTime)value);

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value;
        }
    }
}

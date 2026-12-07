using System.Data;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Dapper reads a SQL <c>date</c> as DateTime; the contracts use DateOnly. Registered once at startup (Dapper applies it to DateOnly? too).</summary>
public sealed class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override DateOnly Parse(object value) => value switch
    {
        DateTime d => DateOnly.FromDateTime(d),
        DateOnly o => o,
        _ => DateOnly.FromDateTime(Convert.ToDateTime(value)),
    };

    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.DbType = DbType.Date;
        parameter.Value = value.ToDateTime(TimeOnly.MinValue);
    }
}

public static class DapperSetup
{
    private static int _done;

    public static void Register()
    {
        if (Interlocked.Exchange(ref _done, 1) == 1) return;
        SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());
    }
}

using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace LocalDelivery.Services;

/// <summary>One database row. Values are null when the column is NULL.</summary>
public class Row : Dictionary<string, object?>
{
    public Row() : base(StringComparer.OrdinalIgnoreCase) { }
    public object? V(string k) => TryGetValue(k, out var v) ? v : null;
    public string S(string k) => V(k) is { } v ? Convert.ToString(v, CultureInfo.InvariantCulture) ?? "" : "";
    public int I(string k) => V(k) is { } v ? Convert.ToInt32(v) : 0;
    public int? IN(string k) => V(k) is { } v ? Convert.ToInt32(v) : null;
    public decimal D(string k) => V(k) is { } v ? Convert.ToDecimal(v, CultureInfo.InvariantCulture) : 0m;
    public decimal? DN(string k) => V(k) is { } v ? Convert.ToDecimal(v, CultureInfo.InvariantCulture) : null;
    public bool B(string k) => V(k) switch { null => false, bool b => b, var v => Convert.ToInt32(v) != 0 };
    public DateTime? DT(string k) => V(k) as DateTime?;
}

/// <summary>The only place that talks to SQL Server. Every page calls a Milestone 2 procedure, function or view through it.</summary>
public class Db
{
    private readonly string _cs;
    private readonly ILogger<Db> _log;
    public Db(IConfiguration cfg, ILogger<Db> log) { _cs = cfg.GetConnectionString("Default")!; _log = log; }

    private static object Val(object? v) => v switch
    {
        null => DBNull.Value,
        DateOnly d => d.ToDateTime(TimeOnly.MinValue),
        TimeOnly t => t.ToTimeSpan(),
        _ => v
    };

    private static void Fill(SqlCommand c, (string, object?)[] p)
    {
        foreach (var (n, v) in p) c.Parameters.AddWithValue(n.StartsWith("@") ? n : "@" + n, Val(v));
    }

    /// <summary>SELECT from a view or table function: Query("SELECT * FROM dbo.h_MyAddresses(@c)", ("c", id))</summary>
    public List<Row> Query(string sql, params (string, object?)[] p)
    {
        var list = new List<Row>();
        using var cn = new SqlConnection(_cs);
        cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        Fill(cmd, p);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            var r = new Row();
            for (int i = 0; i < rd.FieldCount; i++) r[rd.GetName(i)] = rd.IsDBNull(i) ? null : rd.GetValue(i);
            list.Add(r);
        }
        return list;
    }

    public Row? One(string sql, params (string, object?)[] p) => Query(sql, p).FirstOrDefault();

    /// <summary>Scalar function: Scalar("SELECT dbo.h_GetUserId(@u)", ("u", name))</summary>
    public object? Scalar(string sql, params (string, object?)[] p)
    {
        using var cn = new SqlConnection(_cs);
        cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        Fill(cmd, p);
        var o = cmd.ExecuteScalar();
        return o == DBNull.Value ? null : o;
    }

    /// <summary>Runs a Milestone 2 stored procedure and returns its return code (0, -1 ... -9). -99 = unexpected database error.</summary>
    public int Proc(string name, params (string, object?)[] p)
    {
        try
        {
            using var cn = new SqlConnection(_cs);
            cn.Open();
            using var cmd = new SqlCommand(name, cn) { CommandType = CommandType.StoredProcedure };
            Fill(cmd, p);
            var rv = cmd.Parameters.Add("@__rv", SqlDbType.Int);
            rv.Direction = ParameterDirection.ReturnValue;
            cmd.ExecuteNonQuery();
            return rv.Value is int i ? i : -99;
        }
        catch (SqlException ex)
        {
            _log.LogError(ex, "Procedure {Proc} failed", name);
            return -99;
        }
    }
}

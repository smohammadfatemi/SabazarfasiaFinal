using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();
var apiKey = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_API_KEY");
var sqlConnection = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_SQL");
var certificate = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_CERT");
if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length < 32)
    throw new InvalidOperationException("TADBIR_BRIDGE_API_KEY must be configured with at least 32 characters.");
if (string.IsNullOrWhiteSpace(sqlConnection) || string.IsNullOrWhiteSpace(certificate))
    throw new InvalidOperationException("TADBIR_BRIDGE_SQL and TADBIR_BRIDGE_CERT are required.");

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8443, listen => listen.UseHttps(certificate,
        Environment.GetEnvironmentVariable("TADBIR_BRIDGE_CERT_PASSWORD")));
});
builder.Services.AddSingleton(new BridgeOptions(sqlConnection, apiKey));
var app = builder.Build();

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/health" && HttpMethods.IsGet(context.Request.Method))
    {
        await next();
        return;
    }
    var supplied = context.Request.Headers["X-Saba-Bridge-Key"].ToString();
    if (string.IsNullOrWhiteSpace(supplied) &&
        context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        supplied = context.Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();
    var expectedBytes = Encoding.UTF8.GetBytes(apiKey);
    var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
    if (suppliedBytes.Length != expectedBytes.Length ||
        !CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { error = "unauthorized" });
        return;
    }
    await next();
});

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "TadbirSalesBridge", mode = "read-only" }));

app.MapGet("/api/v1/sales/customers", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, Name, PhoneNo, MobileNo, Email, Address, City, Province, Credit, Active, FPId
        FROM dbo.__Customer__
        WHERE FPId=@fp AND (@q='' OR Name LIKE @like OR AccId LIKE @like OR MobileNo LIKE @like)
        ORDER BY Name, Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/products", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, Code, Name, UnitId, MType, Inventory, UnitPrice, BarCode, MDesc, FPId
        FROM dbo.__Merchandise__
        WHERE FPId=@fp AND ISNULL(IsGroup,0)=0 AND (@q='' OR Code LIKE @like OR Name LIKE @like OR BarCode LIKE @like)
        ORDER BY Code, Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/orders", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, SONo, SODate, CustomerId, CustomerName, Total, Discount, Expense, Committed, ReqDate, CurrencyId, CurrencyVal, FPId
        FROM dbo.__SalesOrder__
        WHERE FPId=@fp AND (@q='' OR CONVERT(varchar(30),SONo) LIKE @like OR CustomerName LIKE @like OR SODesc LIKE @like)
        ORDER BY SODate DESC, SONo DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/invoices", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, FactorNo, SPDate, FactorType, CustomerId, CustomerName, Total, Discount, Expense, Committed, Cancelled, CurrencyId, CurrencyVal, FPId
        FROM dbo.__SPFactor__
        WHERE FPId=@fp AND (@q='' OR CONVERT(varchar(30),FactorNo) LIKE @like OR CustomerName LIKE @like OR SPDesc LIKE @like)
        ORDER BY SPDate DESC, FactorNo DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/shipments", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, ShipmentNo, ShipmentDate, CustomerId, CustomerName, SendWay, Committed, Cancelled, ShipmentRefNo, FPId
        FROM dbo.__Shipment__
        WHERE FPId=@fp AND (@q='' OR CONVERT(varchar(30),ShipmentNo) LIKE @like OR CustomerName LIKE @like OR ShipmentRefNo LIKE @like)
        ORDER BY ShipmentDate DESC, ShipmentNo DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/receipts", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, PNo, PayRcv, PayType, PDate, PDesc, CashSum, ChkRcvSum, ChkPaySum, RONo, Reference, FPId
        FROM dbo.__PayRcv__
        WHERE FPId=@fp AND (@q='' OR CONVERT(varchar(30),PNo) LIKE @like OR PDesc LIKE @like OR RONo LIKE @like)
        ORDER BY PDate DESC, PNo DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/contracts", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, ContNo, ContDate, CustId, Subject, StartDate, EndDate, TotalAmount, Status, Accepted, Finalized, CurrencyId, FPId
        FROM dbo.__Contract__
        WHERE FPId=@fp AND (@q='' OR ContNo LIKE @like OR Subject LIKE @like OR ContRef LIKE @like)
        ORDER BY ContDate DESC, ContNo DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/price-lists", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT p.MerchId, m.Code, m.Name, p.Val1, p.Val2, p.Type, p.FPId
        FROM dbo.__SalesPrice__ p
        INNER JOIN dbo.__Merchandise__ m ON m.Id=p.MerchId AND m.FPId=p.FPId
        WHERE p.FPId=@fp AND (@q='' OR m.Code LIKE @like OR m.Name LIKE @like)
        ORDER BY m.Code, p.Type
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/discounts", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT d.MerchId, m.Code, m.Name, d.Discount, d.Type, d.FPId
        FROM dbo.__SalesDiscount__ d
        INNER JOIN dbo.__Merchandise__ m ON m.Id=d.MerchId AND m.FPId=d.FPId
        WHERE d.FPId=@fp AND (@q='' OR m.Code LIKE @like OR m.Name LIKE @like)
        ORDER BY m.Code, d.Type
        """, q, fiscalPeriodId, page, pageSize, ct));

app.Run();

static async Task<IResult> QueryAsync(BridgeOptions cfg, string sql, string? q, int? fiscalPeriodId,
    int? page, int? pageSize, CancellationToken ct)
{
    var fp = fiscalPeriodId.GetValueOrDefault(21);
    if (fp <= 0 || fp > short.MaxValue) return Results.BadRequest(new { error = "invalid_fiscal_period" });
    var p = Math.Max(1, page.GetValueOrDefault(1));
    var size = Math.Clamp(pageSize.GetValueOrDefault(50), 1, 200);
    var term = (q ?? "").Trim();
    if (term.Length > 80) term = term[..80];

    try
    {
        await using var connection = new SqlConnection(cfg.SqlConnection);
        await connection.OpenAsync(ct);
        await VerifyReadOnlyAsync(connection, ct);
        await using var command = new SqlCommand(sql + " OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY", connection)
        { CommandTimeout = 20 };
        command.Parameters.Add("@fp", SqlDbType.SmallInt).Value = (short)fp;
        command.Parameters.Add("@q", SqlDbType.VarChar, 80).Value = term;
        command.Parameters.Add("@like", SqlDbType.VarChar, 82).Value = "%" + term.Replace("%", "[%]").Replace("_", "[_]") + "%";
        command.Parameters.Add("@offset", SqlDbType.Int).Value = (p - 1) * size;
        command.Parameters.Add("@limit", SqlDbType.Int).Value = size;
        var rows = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, ct);
        while (await reader.ReadAsync(ct))
        {
            var row = new Dictionary<string, object?>(reader.FieldCount, StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = await reader.IsDBNullAsync(i, ct) ? null : reader.GetValue(i);
            rows.Add(row);
        }
        return Results.Ok(new { fiscalPeriodId = fp, page = p, pageSize = size, count = rows.Count, items = rows, source = "live-read-only" });
    }
    catch (SqlException)
    {
        return Results.Problem("Read-only source query failed.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}

static async Task VerifyReadOnlyAsync(SqlConnection connection, CancellationToken ct)
{
    var tables = new[] { "dbo.__Customer__", "dbo.__Merchandise__", "dbo.__SalesOrder__",
        "dbo.__SPFactor__", "dbo.__Shipment__", "dbo.__PayRcv__", "dbo.__Contract__",
        "dbo.__SalesPrice__", "dbo.__SalesDiscount__" };
    var checks = new List<string>
    {
        "IS_SRVROLEMEMBER('sysadmin')", "IS_SRVROLEMEMBER('securityadmin')",
        "IS_SRVROLEMEMBER('serveradmin')", "IS_SRVROLEMEMBER('dbcreator')",
        "IS_MEMBER('db_owner')", "IS_MEMBER('db_datawriter')", "IS_MEMBER('db_ddladmin')",
        "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CONTROL')",
        "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE TABLE')",
        "HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','ALTER ANY SCHEMA')"
    };
    foreach (var table in tables)
        foreach (var permission in new[] { "INSERT", "UPDATE", "DELETE", "ALTER", "CONTROL" })
            checks.Add($"HAS_PERMS_BY_NAME('{table}','OBJECT','{permission}')");
    var sql = "SELECT DB_NAME(), " + string.Join(", ", checks);
    await using var command = new SqlCommand(sql, connection) { CommandTimeout = 5 };
    await using var reader = await command.ExecuteReaderAsync(ct);
    if (!await reader.ReadAsync(ct) ||
        !string.Equals(reader.GetString(0), "ASABACOLL", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Unexpected source database.");
    for (var i = 1; i < reader.FieldCount; i++)
        if (reader.IsDBNull(i) || Convert.ToInt32(reader.GetValue(i)) != 0)
            throw new InvalidOperationException("Bridge SQL identity is not strictly read-only.");
}

sealed record BridgeOptions(string SqlConnection, string ApiKey);

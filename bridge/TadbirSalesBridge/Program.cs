using System.Data;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();
var apiKey = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_API_KEY");
var sqlConnection = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_SQL");
var certificate = Environment.GetEnvironmentVariable("TADBIR_BRIDGE_CERT");
var allowHttp = string.Equals(Environment.GetEnvironmentVariable("TADBIR_BRIDGE_ALLOW_HTTP"), "true", StringComparison.OrdinalIgnoreCase);
if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length < 32)
    throw new InvalidOperationException("TADBIR_BRIDGE_API_KEY must be configured with at least 32 characters.");
if (string.IsNullOrWhiteSpace(sqlConnection))
    throw new InvalidOperationException("TADBIR_BRIDGE_SQL is required.");
if (string.IsNullOrWhiteSpace(certificate) && !allowHttp)
    throw new InvalidOperationException("A trusted HTTPS certificate is required unless temporary internal HTTP is explicitly enabled.");

builder.WebHost.ConfigureKestrel(options =>
{
    if (!string.IsNullOrWhiteSpace(certificate))
        options.ListenAnyIP(8443, listen => listen.UseHttps(certificate,
            Environment.GetEnvironmentVariable("TADBIR_BRIDGE_CERT_PASSWORD")));
    else
        options.ListenAnyIP(8085);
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
    var suppliedValid = suppliedBytes.Length == expectedBytes.Length &&
        CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    var remoteAddress = context.Connection.RemoteIpAddress?.MapToIPv4();
    var isAllowListedPortal = remoteAddress is not null &&
        remoteAddress.Equals(System.Net.IPAddress.Parse("192.168.10.10"));
    if (!suppliedValid && !isAllowListedPortal)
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
        SELECT Id, ContNo, ContDate, CustId, Subject, StartDate, EndDate, TotalCost, Status, Accepted, Finalized, CurrencyId, FPId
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

app.MapGet("/api/v1/sales/settlements", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT v.Id, v.SPId, f.FactorNo, f.SPDate, f.CustomerId, f.CustomerName, v.VDate, v.VAmount, v.VDesc, v.RefType, v.RefId, v.RefId2, v.FPId
        FROM dbo.__SPTasvie__ v
        INNER JOIN dbo.__SPFactor__ f ON f.Id=v.SPId AND f.FPId=v.FPId
        WHERE v.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR f.CustomerName LIKE @like OR v.VDesc LIKE @like)
        ORDER BY v.VDate DESC, v.Id DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/returns", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT r.Id, r.SPAId, r.SPId, f.FactorNo, f.SPDate, r.RetAId, r.RetId, r.RetFPId, r.FPId
        FROM dbo.__SPRetArticleLink__ r
        LEFT JOIN dbo.__SPFactor__ f ON f.Id=r.SPId AND f.FPId=r.FPId
        WHERE r.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR CONVERT(varchar(30),r.RetId) LIKE @like)
        ORDER BY r.Id DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/installments", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, InstNo, Amount, Interest, InterestAmount, AssignDate, FirstInstDate, InstAmount, InstCount, InstType, InstDesc, FPId
        FROM dbo.__Installment__
        WHERE FPId=@fp AND (@q='' OR CONVERT(varchar(30),InstNo) LIKE @like OR InstDesc LIKE @like)
        ORDER BY FirstInstDate DESC, InstNo
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/contract-items", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT a.Id, a.ContId, c.ContNo, c.CustId, c.Subject, a.MerchId, m.Code, m.Name, a.Amount, a.UnitPrice, a.StartDate, a.EndDate, a.ContADesc, a.FPId
        FROM dbo.__ContractArticle__ a
        INNER JOIN dbo.__Contract__ c ON c.Id=a.ContId AND c.FPId=a.FPId
        LEFT JOIN dbo.__Merchandise__ m ON m.Id=a.MerchId AND m.FPId=a.FPId
        WHERE a.FPId=@fp AND (@q='' OR c.ContNo LIKE @like OR c.Subject LIKE @like OR m.Code LIKE @like OR m.Name LIKE @like)
        ORDER BY c.ContDate DESC, c.ContNo, a.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/extra-costs", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT c.Id, c.SPId, f.FactorNo, f.SPDate, f.CustomerName, c.Amount, c.CostAccount, c.SPCDesc, c.CurrencyId, c.CurrencyVal, c.FPId
        FROM dbo.__SPCost__ c
        INNER JOIN dbo.__SPFactor__ f ON f.Id=c.SPId AND f.FPId=c.FPId
        WHERE c.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR f.CustomerName LIKE @like OR c.SPCDesc LIKE @like)
        ORDER BY f.SPDate DESC, f.FactorNo, c.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/tax-info", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT t.Id, t.SPId, f.FactorNo, f.SPDate, f.CustomerName, t.SPTaxType, t.FPId
        FROM dbo.__SPTaxExtraInfo__ t
        INNER JOIN dbo.__SPFactor__ f ON f.Id=t.SPId AND f.FPId=t.FPId
        WHERE t.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR f.CustomerName LIKE @like)
        ORDER BY f.SPDate DESC, f.FactorNo, t.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/invoice-items", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT a.Id, a.SPId, f.FactorNo, f.SPDate, a.MerchandiseId, m.Code, m.Name, a.Amount, a.UnitPrice, a.UnitId, a.StockRoomId, a.Remainder, a.NetPrice, a.SPADesc, a.FPId
        FROM dbo.__SPArticle__ a
        INNER JOIN dbo.__SPFactor__ f ON f.Id=a.SPId AND f.FPId=a.FPId
        LEFT JOIN dbo.__Merchandise__ m ON m.Id=a.MerchandiseId AND m.FPId=a.FPId
        WHERE a.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR m.Code LIKE @like OR m.Name LIKE @like)
        ORDER BY f.SPDate DESC, f.FactorNo, a.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/shipment-items", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT a.Id, a.ShipmentId, s.ShipmentNo, s.ShipmentDate, a.MerchandiseId, m.Code, m.Name, a.Amount, a.AcceptedAmount, a.UnitPrice, a.UnitId, a.StockRoomId, a.ShipmentADesc, a.FPId
        FROM dbo.__ShipmentArticle__ a
        INNER JOIN dbo.__Shipment__ s ON s.Id=a.ShipmentId AND s.FPId=a.FPId
        LEFT JOIN dbo.__Merchandise__ m ON m.Id=a.MerchandiseId AND m.FPId=a.FPId
        WHERE a.FPId=@fp AND (@q='' OR CONVERT(varchar(30),s.ShipmentNo) LIKE @like OR m.Code LIKE @like OR m.Name LIKE @like)
        ORDER BY s.ShipmentDate DESC, s.ShipmentNo, a.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/order-invoice-links", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT l.Id, l.SOId, o.SONo, o.SODate, l.SPId, f.FactorNo, f.SPDate, l.SPAId, l.FPId
        FROM dbo.__SalesOrderSP__ l
        INNER JOIN dbo.__SalesOrder__ o ON o.Id=l.SOId AND o.FPId=l.FPId
        LEFT JOIN dbo.__SPFactor__ f ON f.Id=l.SPId AND f.FPId=l.FPId
        WHERE l.FPId=@fp AND (@q='' OR CONVERT(varchar(30),o.SONo) LIKE @like OR CONVERT(varchar(30),f.FactorNo) LIKE @like)
        ORDER BY o.SODate DESC, o.SONo, l.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/order-history", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT h.Id, h.SOId, o.SONo, h.OpType, h.UserId, h.UserName, h.OpDate, h.OpTime, h.FPId
        FROM dbo.__SalesOrderOp__ h
        INNER JOIN dbo.__SalesOrder__ o ON o.Id=h.SOId AND o.FPId=h.FPId
        WHERE h.FPId=@fp AND (@q='' OR CONVERT(varchar(30),o.SONo) LIKE @like OR h.UserName LIKE @like)
        ORDER BY h.OpDate DESC, h.OpTime DESC, h.Id DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/summary", async (int? fiscalPeriodId, BridgeOptions cfg, CancellationToken ct) =>
{
    var fp = fiscalPeriodId.GetValueOrDefault(21);
    if (fp <= 0 || fp > short.MaxValue) return Results.BadRequest(new { error = "invalid_fiscal_period" });
    try
    {
        var sqlBuilder = new SqlConnectionStringBuilder(cfg.SqlConnection)
        {
            DataSource = "localhost", InitialCatalog = "ASABACOLL",
            ApplicationName = "TadbirSalesBridge-ReadOnly",
            ApplicationIntent = ApplicationIntent.ReadOnly, ConnectTimeout = 5,
            Encrypt = false, Pooling = true
        };
        await using var connection = new SqlConnection(sqlBuilder.ConnectionString);
        await connection.OpenAsync(ct);
        await VerifyReadOnlyAsync(connection, ct);
        const string sql = """
            SELECT
              (SELECT COUNT_BIG(*) FROM dbo.__Customer__ WHERE FPId=@fp AND Active=1) AS CustomerCount,
              (SELECT COUNT_BIG(*) FROM dbo.__Merchandise__ WHERE FPId=@fp AND ISNULL(IsGroup,0)=0) AS ProductCount,
              (SELECT COUNT_BIG(*) FROM dbo.__SalesOrder__ WHERE FPId=@fp) AS SalesOrderCount,
              (SELECT COUNT_BIG(*) FROM dbo.__SPFactor__ WHERE FPId=@fp) AS InvoiceCount,
              (SELECT COUNT_BIG(*) FROM dbo.__Shipment__ WHERE FPId=@fp) AS ShipmentCount,
              (SELECT COUNT_BIG(*) FROM dbo.__SPTasvie__ WHERE FPId=@fp) AS SettlementCount,
              (SELECT COUNT_BIG(*) FROM dbo.__PayRcv__ WHERE FPId=@fp) AS ReceiptCount,
              (SELECT COUNT_BIG(*) FROM dbo.__Contract__ WHERE FPId=@fp) AS ContractCount,
              (SELECT COUNT_BIG(*) FROM dbo.__SPRetArticleLink__ WHERE FPId=@fp) AS ReturnLinkCount,
              (SELECT COALESCE(SUM(Total),0) FROM dbo.__SPFactor__ WHERE FPId=@fp AND ISNULL(Cancelled,0)=0) AS InvoiceTotal
            """;
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 20 };
        command.Parameters.Add("@fp", SqlDbType.SmallInt).Value = (short)fp;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return Results.Problem("Sales summary unavailable.", statusCode: 503);
        var values = new Dictionary<string, object?>();
        for (var i = 0; i < reader.FieldCount; i++)
            values[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        return Results.Ok(new { fiscalPeriodId = fp, source = "live-read-only", values });
    }
    catch (SqlException)
    {
        return Results.Problem("Read-only sales summary query failed.", statusCode: 503);
    }
});

app.MapGet("/api/v1/sales/management", async (int? fiscalPeriodId, int? fiscalYear, int? throughMonth, BridgeOptions cfg, CancellationToken ct) =>
{
    var fp = fiscalPeriodId.GetValueOrDefault(21);
    var year = fiscalYear.GetValueOrDefault(new PersianCalendar().GetYear(DateTime.Today));
    var monthLimit = Math.Clamp(throughMonth.GetValueOrDefault(12), 1, 12);
    if (fp <= 0 || fp > short.MaxValue || year is < 1300 or > 1600)
        return Results.BadRequest(new { error = "invalid_fiscal_period_or_year" });
    try
    {
        var calendar = new PersianCalendar();
        var startDate = calendar.ToDateTime(year, 1, 1, 0, 0, 0, 0);
        var endDate = monthLimit == 12
            ? calendar.ToDateTime(year + 1, 1, 1, 0, 0, 0, 0)
            : calendar.ToDateTime(year, monthLimit + 1, 1, 0, 0, 0, 0);

        var sqlBuilder = new SqlConnectionStringBuilder(cfg.SqlConnection)
        {
            DataSource = "localhost", InitialCatalog = "ASABACOLL",
            ApplicationName = "TadbirSalesBridge-ReadOnly",
            ApplicationIntent = ApplicationIntent.ReadOnly, ConnectTimeout = 5,
            Encrypt = false, Pooling = true
        };
        await using var connection = new SqlConnection(sqlBuilder.ConnectionString);
        await connection.OpenAsync(ct);
        await VerifyReadOnlyAsync(connection, ct);

        var invoiceRows = await ReadRowsAsync(connection, """
            SELECT SPDate, Total, Discount
            FROM dbo.__SPFactor__
            WHERE FPId=@fp AND ISNULL(Cancelled,0)=0
              AND SPDate>=@startDate AND SPDate<@endDate
            """, fp, startDate, endDate, ct);

        var monthly = invoiceRows
            .Where(row => row["SPDate"] is DateTime)
            .GroupBy(row => calendar.GetMonth((DateTime)row["SPDate"]!))
            .OrderBy(group => group.Key)
            .Select(group => new
            {
                Month = group.Key,
                InvoiceCount = (long)group.Count(),
                InvoiceTotal = group.Sum(row => Convert.ToDecimal(row["Total"] ?? 0m)),
                DiscountTotal = group.Sum(row => Convert.ToDecimal(row["Discount"] ?? 0m))
            }).ToArray();

        var topCustomers = await ReadRowsAsync(connection, """
    WITH FilteredInvoices AS
    (
        SELECT CustomerId, CustomerName, Total, SPDate, Id
        FROM dbo.__SPFactor__
        WHERE FPId=@fp AND ISNULL(Cancelled,0)=0
          AND SPDate>=@startDate AND SPDate<@endDate
          AND ISNULL(CustomerId,0)>0
    ),
    CustomerTotals AS
    (
        SELECT CustomerId, COUNT_BIG(*) AS InvoiceCount,
               COALESCE(SUM(Total),0) AS InvoiceTotal
        FROM FilteredInvoices
        GROUP BY CustomerId
    ),
    CleanNames AS
    (
        SELECT CustomerId, CustomerName,
               ROW_NUMBER() OVER
               (
                   PARTITION BY CustomerId
                   ORDER BY COUNT_BIG(*) DESC, MAX(SPDate) DESC, CustomerName
               ) AS rn
        FROM FilteredInvoices
        WHERE NULLIF(LTRIM(RTRIM(CustomerName)),'') IS NOT NULL
          AND PATINDEX
          (
              N'%[' + NCHAR(177) + NCHAR(8222) + NCHAR(185) + NCHAR(402) +
              NCHAR(8240) + NCHAR(8224) + NCHAR(8225) + NCHAR(8218) +
              NCHAR(8230) + NCHAR(9578) + NCHAR(710) + NCHAR(63) + NCHAR(65533) + N']%',
              CONVERT(nvarchar(4000), CustomerName)
          ) = 0
        GROUP BY CustomerId, CustomerName
    ),
    FallbackNames AS
    (
        SELECT CustomerId, CustomerName,
               ROW_NUMBER() OVER (PARTITION BY CustomerId ORDER BY SPDate DESC, Id DESC) AS rn
        FROM FilteredInvoices
        WHERE NULLIF(LTRIM(RTRIM(CustomerName)),'') IS NOT NULL
    )
    SELECT TOP (10) totals.CustomerId,
           COALESCE(clean.CustomerName, fallback.CustomerName) AS CustomerName,
           totals.InvoiceCount, totals.InvoiceTotal
    FROM CustomerTotals totals
    LEFT JOIN CleanNames clean ON clean.CustomerId=totals.CustomerId AND clean.rn=1
    LEFT JOIN FallbackNames fallback ON fallback.CustomerId=totals.CustomerId AND fallback.rn=1
    ORDER BY totals.InvoiceTotal DESC, totals.CustomerId
    """, fp, startDate, endDate, ct);

        var topProducts = await ReadRowsAsync(connection, """
            SELECT TOP (10) m.Code, m.Name,
                   COALESCE(SUM(a.Amount),0) AS Quantity,
                   COALESCE(SUM(a.NetPrice),0) AS NetSales
            FROM dbo.__SPArticle__ a
            INNER JOIN dbo.__SPFactor__ f ON f.Id=a.SPId AND f.FPId=a.FPId
            LEFT JOIN dbo.__Merchandise__ m ON m.Id=a.MerchandiseId AND m.FPId=a.FPId
            WHERE a.FPId=@fp AND ISNULL(f.Cancelled,0)=0
              AND f.SPDate>=@startDate AND f.SPDate<@endDate
            GROUP BY m.Code, m.Name
            ORDER BY SUM(a.NetPrice) DESC, m.Code
            """, fp, startDate, endDate, ct);

        return Results.Ok(new
        {
            fiscalPeriodId = fp,
            fiscalYear = year,
            throughMonth = monthLimit,
            source = "live-read-only",
            monthly,
            topCustomers,
            topProducts
        });
    }
    catch (SqlException)
    {
        return Results.Problem("Read-only sales management report query failed.", statusCode: 503);
    }
});

app.MapGet("/api/v1/sales/balances", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT b.SPId, f.FactorNo, f.SPDate, f.CustomerId, f.CustomerName, f.Total, b.Cash, b.Check1, b.PreSPId, b.PreCash, b.PreCheck, b.ExpDate, b.DeliveryDate, b.ExtDate, b.TaxId, b.FPId
        FROM dbo.__SPBalance__ b
        INNER JOIN dbo.__SPFactor__ f ON f.Id=b.SPId AND f.FPId=b.FPId
        WHERE b.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR f.CustomerName LIKE @like)
        ORDER BY f.SPDate DESC, f.FactorNo
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/checks", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT c.SPId, f.FactorNo, f.SPDate, f.CustomerName, c.ChkId, c.ChkFPId, c.FPId
        FROM dbo.__SPCHK__ c
        INNER JOIN dbo.__SPFactor__ f ON f.Id=c.SPId AND f.FPId=c.FPId
        WHERE c.FPId=@fp AND (@q='' OR CONVERT(varchar(30),f.FactorNo) LIKE @like OR f.CustomerName LIKE @like OR CONVERT(varchar(30),c.ChkId) LIKE @like)
        ORDER BY f.SPDate DESC, f.FactorNo
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/receipt-lines", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT a.Id, a.PayId, p.PNo, p.PDate, p.PayRcv, p.PDesc, a.PayType, a.CashId, a.CheckId, a.FPId
        FROM dbo.__PayRcvArticle__ a
        INNER JOIN dbo.__PayRcv__ p ON p.Id=a.PayId AND p.FPId=a.FPId
        WHERE a.FPId=@fp AND (@q='' OR CONVERT(varchar(30),p.PNo) LIKE @like OR p.PDesc LIKE @like OR CONVERT(varchar(30),a.CheckId) LIKE @like)
        ORDER BY p.PDate DESC, p.PNo, a.Id
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/customer-discounts", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT d.MerchId, m.Code, m.Name, d.CustId, c.Name AS CustomerName, d.Discount, d.FPId
        FROM dbo.__MerchCustDiscount__ d
        INNER JOIN dbo.__Merchandise__ m ON m.Id=d.MerchId AND m.FPId=d.FPId
        INNER JOIN dbo.__Customer__ c ON c.Id=d.CustId AND c.FPId=d.FPId
        WHERE d.FPId=@fp AND (@q='' OR m.Code LIKE @like OR m.Name LIKE @like OR c.Name LIKE @like)
        ORDER BY c.Name, m.Code
        """, q, fiscalPeriodId, page, pageSize, ct));

app.MapGet("/api/v1/sales/stock-orders", (string? q, int? fiscalPeriodId, int? page, int? pageSize, BridgeOptions cfg, CancellationToken ct) =>
    QueryAsync(cfg, """
        SELECT Id, RONo, RODate, ROType, Committed, ROReference, StockRoomId, RODesc, RcvrName, RequesterAcc, RefNo, PReqNo, POrderNo, TransId, FPId
        FROM dbo.__StRcptOrder__
        WHERE FPId=@fp AND (@q='' OR CONVERT(varchar(30),RONo) LIKE @like OR RODesc LIKE @like OR RcvrName LIKE @like OR RefNo LIKE @like)
        ORDER BY RODate DESC, RONo DESC
        """, q, fiscalPeriodId, page, pageSize, ct));

app.Run();

static async Task<IReadOnlyList<Dictionary<string, object?>>> ReadRowsAsync(
    SqlConnection connection, string sql, int fiscalPeriodId, DateTime startDate, DateTime endDate, CancellationToken ct)
{
    await using var command = new SqlCommand(sql, connection) { CommandTimeout = 20 };
    command.Parameters.Add("@fp", SqlDbType.SmallInt).Value = checked((short)fiscalPeriodId);
    command.Parameters.Add("@startDate", SqlDbType.DateTime).Value = startDate;
    command.Parameters.Add("@endDate", SqlDbType.DateTime).Value = endDate;
    await using var reader = await command.ExecuteReaderAsync(ct);
    var rows = new List<Dictionary<string, object?>>();
    while (await reader.ReadAsync(ct))
    {
        var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < reader.FieldCount; i++)
            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        rows.Add(row);
    }
    return rows;
}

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
        var sqlBuilder = new SqlConnectionStringBuilder(cfg.SqlConnection)
        {
            DataSource = "localhost",
            InitialCatalog = "ASABACOLL",
            ApplicationName = "TadbirSalesBridge-ReadOnly",
            ApplicationIntent = ApplicationIntent.ReadOnly,
            ConnectTimeout = 5,
            Encrypt = false,
            Pooling = true
        };
        await using var connection = new SqlConnection(sqlBuilder.ConnectionString);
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
        "dbo.__SalesPrice__", "dbo.__SalesDiscount__", "dbo.__SPTasvie__", "dbo.__SPRetArticleLink__",
        "dbo.__Installment__", "dbo.__ContractArticle__", "dbo.__SPCost__", "dbo.__SPTaxExtraInfo__", "dbo.__SPArticle__", "dbo.__ShipmentArticle__",
        "dbo.__SPBalance__", "dbo.__SPCHK__", "dbo.__PayRcvArticle__", "dbo.__MerchCustDiscount__", "dbo.__StRcptOrder__", "dbo.__SalesOrderSP__", "dbo.__SalesOrderOp__" };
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
    var writeCheckCount = checks.Count;
    foreach (var table in tables)
        checks.Add($"HAS_PERMS_BY_NAME('{table}','OBJECT','SELECT')");
    var sql = "SELECT DB_NAME(), " + string.Join(", ", checks);
    await using var command = new SqlCommand(sql, connection) { CommandTimeout = 5 };
    await using var reader = await command.ExecuteReaderAsync(ct);
    if (!await reader.ReadAsync(ct) ||
        !string.Equals(reader.GetString(0), "ASABACOLL", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Unexpected source database.");
    for (var i = 1; i <= writeCheckCount; i++)
        if (reader.IsDBNull(i) || Convert.ToInt32(reader.GetValue(i)) != 0)
            throw new InvalidOperationException("Bridge SQL identity is not strictly read-only.");
    for (var i = writeCheckCount + 1; i < reader.FieldCount; i++)
        if (reader.IsDBNull(i) || Convert.ToInt32(reader.GetValue(i)) != 1)
            throw new InvalidOperationException("Bridge SQL identity lacks SELECT permission on a required sales table.");
}

sealed record BridgeOptions(string SqlConnection, string ApiKey);

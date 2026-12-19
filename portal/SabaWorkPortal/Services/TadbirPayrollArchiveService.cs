using System.Data;
using Microsoft.Data.SqlClient;

namespace SabaWorkPortal.Services;

public sealed record PayrollArchivePeriod(DateTime PayDate, int SlipCount);
public sealed record PayrollArchiveSlip(int Code, int PersonId, string EmployeeNumber, string FirstName,
    string LastName, DateTime PayDate, decimal Benefits, decimal Deductions)
{
    // Mirrors Tadbir's __RepPrsPaymentI__: net = JameMazaya - JameKosoor.
    public decimal NetPay => Benefits - Deductions;
}
public sealed record PayrollArchiveHeader(int Code, int PersonId, string EmployeeNumber, string FirstName,
    string LastName, DateTime PayDate, decimal Benefits, decimal Deductions, decimal TaxableMonthly,
    decimal TaxableNonMonthly, decimal TaxMonthly, decimal TaxNonMonthly, decimal InsuranceBase,
    decimal InsuranceShare, decimal WorkDays, decimal BaseAmount)
{
    // Use the persisted header totals, not a re-sum of detail rows with report-specific FType filters.
    public decimal NetPay => Benefits - Deductions;
}
public sealed record PayrollArchiveLine(string FactorName, int FactorCode, int FactorType,
    int DetailCode, decimal Amount);

public sealed class TadbirPayrollArchiveService(IConfiguration configuration)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration.GetConnectionString("TadbirPayrollArchive"));

    private async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var configured = configuration.GetConnectionString("TadbirPayrollArchive");
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Payroll archive connection is not configured.");
        var builder = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = "Tadbir_Staging_SABACOLL",
            ApplicationName = "SabaWorkPortal Payroll Archive ReadOnly",
            ConnectTimeout = 5,
            ApplicationIntent = ApplicationIntent.ReadOnly,
            Pooling = true
        };
        var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT DB_NAME(), DATABASEPROPERTYEX(DB_NAME(),'Updateability')", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken) ||
            !string.Equals(reader.GetString(0), "Tadbir_Staging_SABACOLL", StringComparison.Ordinal) ||
            !string.Equals(Convert.ToString(reader.GetValue(1)), "READ_ONLY", StringComparison.OrdinalIgnoreCase))
        {
            await connection.DisposeAsync();
            throw new InvalidOperationException("Payroll source is not the expected read-only staging database.");
        }
        await reader.DisposeAsync();
        return connection;
    }

    public async Task<IReadOnlyList<PayrollArchivePeriod>> GetPeriodsAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        const string sql = """
            SELECT CONVERT(date, PayDate) AS PayDate, COUNT_BIG(*) AS SlipCount
            FROM dbo.__PayEmpPay__
            WHERE PayDate IS NOT NULL AND Code > 0
            GROUP BY CONVERT(date, PayDate)
            ORDER BY PayDate DESC;
            """;
        var rows = new List<PayrollArchivePeriod>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 15 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(new PayrollArchivePeriod(reader.GetDateTime(0), checked((int)reader.GetInt64(1))));
        return rows;
    }

    public async Task<IReadOnlyList<PayrollArchiveSlip>> GetSlipsAsync(DateTime payDate, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        const string sql = """
            SELECT p.Code, p.PrsId, CONVERT(varchar(32), e.Code), e.Name, e.Family, p.PayDate,
                   COALESCE(p.JameMazaya,0), COALESCE(p.JameKosoor,0)
            FROM dbo.__PayEmpPay__ p
            INNER JOIN dbo.__Personnel__ e ON e.Id = p.PrsId
            WHERE p.PayDate >= @PayDate AND p.PayDate < DATEADD(day,1,@PayDate) AND p.Code > 0
            ORDER BY e.FamilySort, e.NameSort, e.Code;
            """;
        var rows = new List<PayrollArchiveSlip>();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 20 };
        command.Parameters.Add("@PayDate", SqlDbType.DateTime).Value = payDate.Date;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            rows.Add(new PayrollArchiveSlip(reader.GetInt32(0), reader.GetInt32(1),
                reader.IsDBNull(2) ? "" : reader.GetString(2).Trim(),
                reader.IsDBNull(3) ? "" : reader.GetString(3).Trim(),
                reader.IsDBNull(4) ? "" : reader.GetString(4).Trim(),
                reader.GetDateTime(5), ToMoney(reader.GetValue(6)), ToMoney(reader.GetValue(7))));
        return rows;
    }

    public async Task<(PayrollArchiveHeader Header, IReadOnlyList<PayrollArchiveLine> Lines)?> GetSlipAsync(
        DateTime payDate, int code, int personId, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken);
        const string headerSql = """
            SELECT p.Code, p.PrsId, CONVERT(varchar(32), e.Code), e.Name, e.Family, p.PayDate,
                   COALESCE(p.JameMazaya,0), COALESCE(p.JameKosoor,0),
                   COALESCE(p.TotalTaxableM,0), COALESCE(p.TotalTaxableNM,0),
                   COALESCE(p.TaxM,0), COALESCE(p.TaxNM,0), COALESCE(p.TotalBimeh,0),
                   COALESCE(p.BimehShare,0), COALESCE(p.KarkardUdy,0), COALESCE(p.Mabna,0)
            FROM dbo.__PayEmpPay__ p
            INNER JOIN dbo.__Personnel__ e ON e.Id = p.PrsId
            WHERE p.Code=@Code AND p.PrsId=@PersonId
              AND p.PayDate >= @PayDate AND p.PayDate < DATEADD(day,1,@PayDate);
            """;
        PayrollArchiveHeader header;
        await using (var command = new SqlCommand(headerSql, connection) { CommandTimeout = 15 })
        {
            command.Parameters.Add("@Code", SqlDbType.Int).Value = code;
            command.Parameters.Add("@PersonId", SqlDbType.Int).Value = personId;
            command.Parameters.Add("@PayDate", SqlDbType.DateTime).Value = payDate.Date;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return null;
            header = new PayrollArchiveHeader(reader.GetInt32(0), reader.GetInt32(1),
                reader.IsDBNull(2) ? "" : reader.GetString(2).Trim(),
                reader.IsDBNull(3) ? "" : reader.GetString(3).Trim(),
                reader.IsDBNull(4) ? "" : reader.GetString(4).Trim(),
                reader.GetDateTime(5), ToMoney(reader.GetValue(6)), ToMoney(reader.GetValue(7)),
                ToMoney(reader.GetValue(8)), ToMoney(reader.GetValue(9)), ToMoney(reader.GetValue(10)),
                ToMoney(reader.GetValue(11)), ToMoney(reader.GetValue(12)), ToMoney(reader.GetValue(13)),
                ToMoney(reader.GetValue(14)), ToMoney(reader.GetValue(15)));
        }

        const string linesSql = """
            SELECT COALESCE(f.Name, N'عامل نامشخص'), COALESCE(f.Code,0), d.FType, d.Code,
                   SUM(COALESCE(d.FactorValue,0))
            FROM dbo.__PayEmpPayDetails__ d
            LEFT JOIN dbo.__PayFactors__ f ON f.Id=d.FactorId
            WHERE d.EmpPayCode=@Code AND d.PrsId=@PersonId
            GROUP BY f.Name, f.Code, d.FType, d.Code
            ORDER BY d.FType, f.Code, d.Code;
            """;
        var lines = new List<PayrollArchiveLine>();
        await using (var command = new SqlCommand(linesSql, connection) { CommandTimeout = 15 })
        {
            command.Parameters.Add("@Code", SqlDbType.Int).Value = code;
            command.Parameters.Add("@PersonId", SqlDbType.Int).Value = personId;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                lines.Add(new PayrollArchiveLine(reader.GetString(0).Trim(), reader.GetInt32(1),
                    reader.GetInt32(2), reader.GetInt32(3), ToMoney(reader.GetValue(4))));
        }
        return (header, lines);
    }

    private static decimal ToMoney(object value) => Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
}
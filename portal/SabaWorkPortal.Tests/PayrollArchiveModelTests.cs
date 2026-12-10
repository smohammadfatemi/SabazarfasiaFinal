using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PayrollArchiveModelTests
{
    [Fact]
    public void NetPay_uses_persisted_header_totals()
    {
        var payDate = new DateTime(2026, 10, 23);
        var slip = new PayrollArchiveSlip(10, 20, "1001", "نام", "خانوادگی", payDate, 100_000m, 30_000m);
        var header = new PayrollArchiveHeader(10, 20, "1001", "نام", "خانوادگی", payDate,
            100_000m, 30_000m, 0m, 0m, 0m, 0m, 0m, 0m, 30m, 100_000m);

        Assert.Equal(70_000m, slip.NetPay);
        Assert.Equal(70_000m, header.NetPay);
    }

    [Fact]
    public void Employer_cost_is_not_part_of_the_employee_net_formula()
    {
        var payDate = new DateTime(2026, 10, 23);
        var header = new PayrollArchiveHeader(10, 20, "1001", "نام", "خانوادگی", payDate,
            100_000m, 30_000m, 0m, 0m, 0m, 0m, 0m, 15_000m, 30m, 100_000m);

        Assert.Equal(70_000m, header.NetPay);
    }
}

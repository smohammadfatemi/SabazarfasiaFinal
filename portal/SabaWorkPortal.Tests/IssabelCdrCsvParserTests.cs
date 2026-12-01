using System.Text;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class IssabelCdrCsvParserTests
{
    private readonly IssabelCdrCsvParser _parser = new();

    [Fact]
    public void Parse_PreservesLongUniqueIdsAndPhoneNumbersAsText()
    {
        const string csv = "Date,Source,Ring Group,Destination,Src. Channel,Account Code,Dst. Channel,Status,Duration,UniqueID,Recording,Cnum,Cnam,Outbound Cnum,DID\n" +
            "2026-12-01 14:06:17,09120749054,,200,SIP/200-00000372,,SIP/200-00000373,ANSWERED,101s (1m 41s),1796121377.6583,call.wav,09120749054,مشتری,,,";
        var result = _parser.Parse(Encoding.UTF8.GetBytes(csv));
        var row = Assert.Single(result.Rows);
        Assert.Equal("1796121377.6583", row.UniqueId);
        Assert.Equal("09120749054", row.Source);
        Assert.Equal("09120749054", row.CallerNormalized);
        Assert.Equal(101, row.DurationSeconds);
    }

    [Fact]
    public void Parse_SkipsScientificNotationUniqueIdInsteadOfImportingCorruptedKey()
    {
        const string csv = "Date,Source,Ring Group,Destination,Src. Channel,Account Code,Dst. Channel,Status,Duration,UniqueID,Recording,Cnum,Cnam,Outbound Cnum,DID\n" +
            "2026-12-01,200,,09120000000,SIP/200-abc,,SIP/provider,ANSWERED,12s,1.8E+09,call.wav,200,,,,";
        var result = _parser.Parse(Encoding.UTF8.GetBytes(csv));
        Assert.Empty(result.Rows);
        Assert.Equal(1, result.InvalidRows);
    }

    [Fact]
    public void NormalizePhone_ConvertsPersianDigitsAndIranCountryPrefix()
    {
        Assert.Equal("09123456789", IssabelCdrCsvParser.NormalizePhone(" +۹۸ ۹۱۲ ۳۴۵ ۶۷۸۹ "));
    }

    [Fact]
    public void Parse_HandlesQuotedCommasAndDuplicateRows()
    {
        const string csv = "Date,Source,Ring Group,Destination,Src. Channel,Account Code,Dst. Channel,Status,Duration,UniqueID,Recording,Cnum,Cnam,Outbound Cnum,DID\n" +
            "2026-12-01,200,,09120000000,SIP/200-abc,,SIP/provider,ANSWERED,12s,1796121377.6583,call.wav,200,\"Customer, Inc.\",,,\n" +
            "2026-12-01,200,,09120000000,SIP/200-abc,,SIP/provider,ANSWERED,12s,1796121377.6583,call.wav,200,\"Customer, Inc.\",,,";
        var result = _parser.Parse(Encoding.UTF8.GetBytes(csv));
        Assert.Single(result.Rows);
        Assert.Equal(1, result.DuplicateRows);
    }
}

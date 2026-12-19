using SabaWorkPortal.Pages.Finance;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class TreasuryCsvParsingTests
{
    [Fact]
    public void ParsesQuotedCommasAndEscapedQuotes()
    {
        const string csv = "1405/09/28,\"REF,001\",\"واریز، بابت فروش\",1250,0,5000\n1405/09/29,R2,\"گفت \"\"تأیید\"\" شد\",0,250,4750";
        using var reader = new StringReader(csv);

        var rows = TreasuryOperationsModel.ParseCsvRecords(reader);

        Assert.Equal(2, rows.Count);
        Assert.Equal("REF,001", rows[0][1]);
        Assert.Equal("واریز، بابت فروش", rows[0][2]);
        Assert.Equal("گفت \"تأیید\" شد", rows[1][2]);
        Assert.Equal("4750", rows[1][5]);
    }

    [Fact]
    public void PreservesEmptyColumnsAndMultilineQuotedDescriptions()
    {
        const string csv = "1405/09/28,,\"شرح سطر اول\nادامه شرح\",100,0,";
        using var reader = new StringReader(csv);

        var rows = TreasuryOperationsModel.ParseCsvRecords(reader);

        Assert.Single(rows);
        Assert.Equal("", rows[0][1]);
        Assert.Equal("شرح سطر اول\nادامه شرح", rows[0][2]);
        Assert.Equal("", rows[0][5]);
    }

    [Fact]
    public void RejectsMalformedQuotedCsv()
    {
        using var reader = new StringReader("1405/09/28,R1,\"شرح ناقص,100,0");

        Assert.Throws<Microsoft.VisualBasic.FileIO.MalformedLineException>(
            () => TreasuryOperationsModel.ParseCsvRecords(reader));
    }

    [Fact]
    public void ReadsUtf8PersianTextWithoutChangingContent()
    {
        const string csv = "1405/09/28,R1,\"شرح بانکی فارسی\",100,0";
        using var reader = new StringReader(csv);

        var rows = TreasuryOperationsModel.ParseCsvRecords(reader);

        Assert.Equal("شرح بانکی فارسی", rows[0][2]);
    }
}

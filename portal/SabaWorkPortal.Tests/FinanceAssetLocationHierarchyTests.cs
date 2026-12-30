using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceAssetLocationHierarchyTests
{
    [Fact]
    public void RootLocation_StartsAtLevelOne()
    {
        var result = FinanceAssetLocationHierarchy.Create("SITE", null, null, null, null);

        Assert.Equal(1, result.Level);
        Assert.Equal("SITE", result.C1);
        Assert.Null(result.C2);
        Assert.Null(result.C3);
        Assert.Null(result.C4);
    }

    [Fact]
    public void ChildLocation_PreservesFourLevelPath()
    {
        var level2 = FinanceAssetLocationHierarchy.Create("BLD", 1, "SITE", null, null);
        var level3 = FinanceAssetLocationHierarchy.Create("FLR", 2, level2.C1, level2.C2, level2.C3);
        var level4 = FinanceAssetLocationHierarchy.Create("ROOM", 3, level3.C1, level3.C2, level3.C3);

        Assert.Equal(2, level2.Level);
        Assert.Equal(("SITE", "BLD", null, null), (level2.C1, level2.C2, level2.C3, level2.C4));
        Assert.Equal(("SITE", "BLD", "FLR", null), (level3.C1, level3.C2, level3.C3, level3.C4));
        Assert.Equal(("SITE", "BLD", "FLR", "ROOM"), (level4.C1, level4.C2, level4.C3, level4.C4));
    }

    [Fact]
    public void FifthLevel_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FinanceAssetLocationHierarchy.Create("SUBROOM", 4, "SITE", "BLD", "FLR"));
    }

    [Fact]
    public void IncompleteParentPath_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            FinanceAssetLocationHierarchy.Create("FLR", 2, "SITE", null, null));
    }

    [Theory]
    [InlineData("AB", 2, true)]
    [InlineData("ABC", 2, false)]
    [InlineData("  A  ", 1, true)]
    public void CodeLength_UsesConfiguredLevelLimit(string code, int maxLength, bool expected)
    {
        Assert.Equal(expected, FinanceAssetLocationHierarchy.IsCodeLengthValid(code, maxLength));
    }

    [Fact]
    public void CodeLength_RejectsInvalidConfiguration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FinanceAssetLocationHierarchy.IsCodeLengthValid("A", 9));
    }}

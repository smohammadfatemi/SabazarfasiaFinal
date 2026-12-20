using Xunit;

public sealed class ExternalConnectorPolicyTests
{
    [Fact]
    public void Accepts_CamelCase_Allowlist_And_Requires_Key_Column()
    {
        const string json = """
        [
          {"schema":"dbo","table":"SalesHistory","keyColumn":"Id","columns":["Id","ProductCode","Quantity"]}
        ]
        """;
        var allowed = SqlServerReadOnlyConnector.ParseAndValidateAllowedObjects(json);
        Assert.Single(allowed);
        Assert.Equal("SalesHistory", allowed[0].Table);
        Assert.Contains("Id", allowed[0].Columns);
    }

    [Theory]
    [InlineData("تولید.دستورهای_تولید")]
    [InlineData("نگهداری.دارایی‌ها")]
    [InlineData("مالی.اسناد_حسابداری")]
    public void Accepts_Allowed_Module_Target_Datasets(string targetKey)
    {
        Assert.True(UmiMomSnapshotDatasetKeys.IsAllowed(targetKey));
    }

    [Theory]
    [InlineData("dbo.Users")]
    [InlineData("SELECT * FROM Users")]
    public void Rejects_Unknown_Module_Target_Datasets(string targetKey)
    {
        Assert.False(UmiMomSnapshotDatasetKeys.IsAllowed(targetKey));
    }

    [Fact]
    public void Rejects_SQL_Identifier_Injection_In_Allowlist()
    {
        const string json = """
        [
          {"schema":"dbo","table":"Sales]; DROP TABLE Users;--","keyColumn":"Id","columns":["Id","Quantity"]}
        ]
        """;
        Assert.Throws<ArgumentException>(() => SqlServerReadOnlyConnector.ParseAndValidateAllowedObjects(json));
    }

    [Fact]
    public void Rejects_Allowlist_Without_Stable_Key_Column()
    {
        const string json = """
        [
          {"schema":"dbo","table":"SalesHistory","keyColumn":"Id","columns":["ProductCode","Quantity"]}
        ]
        """;
        Assert.Throws<ArgumentException>(() => SqlServerReadOnlyConnector.ParseAndValidateAllowedObjects(json));
    }

    [Theory]
    [InlineData("UMIMOM_CONNECTOR_PORTAL_READONLY")]
    [InlineData("UMIMOM_CONNECTOR_ERP_01")]
    public void Accepts_Environment_Secret_Reference(string reference)
    {
        SqlServerReadOnlyConnector.ValidateSecretReference(reference);
    }

    [Theory]
    [InlineData("password")]
    [InlineData("ConnectionStrings__Portal")]
    [InlineData("UMIMOM_CONNECTOR;DROP")]
    public void Rejects_Unsafe_Secret_Reference(string reference)
    {
        Assert.Throws<ArgumentException>(() => SqlServerReadOnlyConnector.ValidateSecretReference(reference));
    }
}

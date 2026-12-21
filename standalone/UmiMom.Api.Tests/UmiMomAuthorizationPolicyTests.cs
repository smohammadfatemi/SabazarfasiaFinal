using System.Security.Claims;
using Xunit;

public sealed class UmiMomAuthorizationPolicyTests
{
    private static ClaimsPrincipal User(params string[] roles)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "test") }.Concat(roles.Select(r => new Claim(ClaimTypes.Role, r))), "test");
        return new ClaimsPrincipal(identity);
    }

    [Fact] public void Viewer_Can_Read_But_Cannot_Create_Project() { var u=User("Viewer"); Assert.True(UmiMomAuthorizationPolicy.CanAccess("GET", "/api/umi-mom/projects", u)); Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/projects", u)); }
    [Fact] public void Analyst_Can_Edit_Market_And_Economic_Cases_But_Not_Connectors() { var u=User("Analyst"); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/market/sales-history", u)); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/orders", u)); Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/connectors", u)); }
    [Fact] public void Planner_Can_Run_Schedules_But_Cannot_Configure_Connectors() { var u=User("Planner"); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/planning/schedules", u)); Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/connectors", u)); }
    [Fact] public void DataAdmin_Can_Import_Data_But_Cannot_Run_Production_Schedules() { var u=User("DataAdmin"); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/connectors/1/import", u)); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/market/sales-history", u)); Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/planning/schedules", u)); }
    [Fact] public void Loan_Schedule_Application_Requires_Planner_Or_Admin() { Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/scenarios/00000000-0000-0000-0000-000000000001/loan-schedule/apply", User("Analyst"))); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/scenarios/00000000-0000-0000-0000-000000000001/loan-schedule/apply", User("Planner"))); }
    [Fact] public void Engineering_Writes_Require_Analyst_Planner_Or_Admin() { Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/projects/00000000-0000-0000-0000-000000000001/engineering/items", User("Analyst"))); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/projects/00000000-0000-0000-0000-000000000001/engineering/boms", User("Planner"))); Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/projects/00000000-0000-0000-0000-000000000001/engineering/items", User("Viewer"))); Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/projects/00000000-0000-0000-0000-000000000001/engineering/items", User("DataAdmin"))); }
    [Fact] public void Unknown_Write_Endpoints_Default_Deny_For_Non_Admin() { Assert.False(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/new-sensitive-feature", User("Analyst"))); Assert.True(UmiMomAuthorizationPolicy.CanAccess("POST", "/api/umi-mom/new-sensitive-feature", User("Admin"))); }
    [Fact] public void Anonymous_User_Cannot_Read_Product_Data() { Assert.False(UmiMomAuthorizationPolicy.CanAccess("GET", "/api/umi-mom/projects", new ClaimsPrincipal(new ClaimsIdentity()))); }
}

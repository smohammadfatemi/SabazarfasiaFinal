using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public sealed record LoginRequest(string? UserName, string? Password, bool RememberMe = false);
public sealed record CreateLocalUserRequest(string? UserName, string? Email, string? Password, string[]? Roles);

public static class UmiMomIdentityBootstrapper
{
    public static readonly string[] SupportedRoles = ["Admin", "DataAdmin", "Analyst", "Planner", "Approver", "Viewer"];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var role in SupportedRoles)
            if (!await roles.RoleExistsAsync(role))
            {
                var created = await roles.CreateAsync(new IdentityRole(role));
                if (!created.Succeeded) throw new InvalidOperationException($"Could not create UMI-MOM role {role}: {string.Join("; ", created.Errors.Select(x => x.Description))}");
            }

        var userName = Environment.GetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER");
        var password = Environment.GetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD");
        if (string.IsNullOrWhiteSpace(userName) && string.IsNullOrWhiteSpace(password))
        {
            if (!await users.Users.AnyAsync(ct))
                throw new InvalidOperationException("No UMI-MOM administrator exists. Configure UMIMOM_BOOTSTRAP_ADMIN_USER and UMIMOM_BOOTSTRAP_ADMIN_PASSWORD for first startup.");
            return;
        }
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Both UMIMOM_BOOTSTRAP_ADMIN_USER and UMIMOM_BOOTSTRAP_ADMIN_PASSWORD must be configured together.");
        if (password.Length < 14)
            throw new InvalidOperationException("Bootstrap administrator password must contain at least 14 characters.");

        var admin = await users.FindByNameAsync(userName);
        if (admin is null)
        {
            admin = new IdentityUser { UserName = userName, Email = userName.Contains('@') ? userName : null, EmailConfirmed = false };
            var created = await users.CreateAsync(admin, password);
            if (!created.Succeeded)
                throw new InvalidOperationException($"Could not create bootstrap administrator: {string.Join("; ", created.Errors.Select(x => x.Description))}");
        }
        if (!await users.IsInRoleAsync(admin, "Admin"))
        {
            var assigned = await users.AddToRoleAsync(admin, "Admin");
            if (!assigned.Succeeded)
                throw new InvalidOperationException($"Could not assign Admin role: {string.Join("; ", assigned.Errors.Select(x => x.Description))}");
        }
    }
}

public static class UmiMomAuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapUmiMomAuthentication(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/auth/csrf", (IAntiforgery antiforgery, HttpContext context) =>
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Ok(new { requestToken = tokens.RequestToken });
        }).AllowAnonymous();

        endpoints.MapPost("/api/auth/login", async (LoginRequest request,
            UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { error = "username_and_password_required" });
            var user = await users.FindByNameAsync(request.UserName.Trim());
            if (user is null) return Results.Unauthorized();
            var result = await signIn.PasswordSignInAsync(user, request.Password, request.RememberMe, lockoutOnFailure: true);
            if (!result.Succeeded) return Results.Unauthorized();
            return Results.Ok(new { authenticated = true, userName = user.UserName, roles = await users.GetRolesAsync(user) });
        }).AllowAnonymous();

        endpoints.MapGet("/api/auth/me", async (HttpContext context, UserManager<IdentityUser> users) =>
        {
            var user = await users.GetUserAsync(context.User);
            if (user is null) return Results.Unauthorized();
            return Results.Ok(new { authenticated = true, userName = user.UserName, roles = await users.GetRolesAsync(user) });
        }).RequireAuthorization();

        endpoints.MapPost("/api/auth/logout", async (SignInManager<IdentityUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.Ok(new { authenticated = false });
        }).RequireAuthorization();

        endpoints.MapGet("/api/auth/users", async (UserManager<IdentityUser> users) =>
        {
            var rows = await users.Users.AsNoTracking().OrderBy(x => x.UserName).ToListAsync();
            var result = new List<object>();
            foreach (var user in rows)
                result.Add(new { user.Id, user.UserName, user.Email, Roles = await users.GetRolesAsync(user), user.LockoutEnd });
            return Results.Ok(result);
        }).RequireAuthorization(policy => policy.RequireRole("Admin"));

        endpoints.MapPost("/api/auth/users", async (CreateLocalUserRequest request,
            UserManager<IdentityUser> users, RoleManager<IdentityRole> roles) =>
        {
            if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password) ||
                request.UserName.Length > 120 || request.Password.Length < 14)
                return Results.BadRequest(new { error = "valid_username_and_14_character_password_required" });
            var requestedRoles = request.Roles?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? ["Viewer"];
            if (requestedRoles.Length == 0 || requestedRoles.Any(role => !UmiMomIdentityBootstrapper.SupportedRoles.Contains(role, StringComparer.OrdinalIgnoreCase)))
                return Results.BadRequest(new { error = "unsupported_role" });
            foreach (var role in requestedRoles)
                if (!await roles.RoleExistsAsync(role))
                    return Results.BadRequest(new { error = "role_not_configured" });
            var user = new IdentityUser { UserName = request.UserName.Trim(), Email = request.Email?.Trim(), EmailConfirmed = false };
            var created = await users.CreateAsync(user, request.Password);
            if (!created.Succeeded)
                return Results.ValidationProblem(created.Errors.ToDictionary(x => x.Code, x => new[] { x.Description }));
            var assigned = await users.AddToRolesAsync(user, requestedRoles);
            if (!assigned.Succeeded)
            {
                await users.DeleteAsync(user);
                return Results.Problem("Could not assign requested roles.", statusCode: 500);
            }
            return Results.Created($"/api/auth/users/{user.Id}", new { user.Id, user.UserName, user.Email, roles = requestedRoles });
        }).RequireAuthorization(policy => policy.RequireRole("Admin"));

        return endpoints;
    }
}

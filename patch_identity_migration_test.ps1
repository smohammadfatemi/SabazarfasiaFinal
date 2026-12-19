$p='C:\SabaWorkPortal-umi-mom\standalone\UmiMom.Api.Tests\StandaloneMigrationTests.cs'
$s=[IO.File]::ReadAllText($p,[Text.Encoding]::UTF8)
$s=$s.Replace('Assert.Equal(5, (await db.Database.GetAppliedMigrationsAsync()).Count());','Assert.Equal(6, (await db.Database.GetAppliedMigrationsAsync()).Count());' + [Environment]::NewLine + '        await using var identityCommand = connection.CreateCommand();' + [Environment]::NewLine + '        identityCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = ''table'' AND name = ''AspNetUsers''";' + [Environment]::NewLine + '        Assert.Equal(1L, (long)(await identityCommand.ExecuteScalarAsync())!);')
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($false))

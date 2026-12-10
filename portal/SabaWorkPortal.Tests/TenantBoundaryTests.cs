using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class TenantBoundaryTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    private static async Task SeedRequestAsync(string databaseName, int companyId, string ticketCode)
    {
        await using var db = CreateContext(databaseName, companyId);
        db.ServiceRequests.Add(new ServiceRequest
        {
            TicketCode = ticketCode,
            RequesterId = $"user-{companyId}",
            Subject = $"Company {companyId} request",
            Description = "Tenant boundary test",
            Category = "test"
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task ProjectMembers_QueryFilterOnlyReturnsSelectedCompanyRows()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await using (var companyOne = CreateContext(databaseName, 1))
        {
            companyOne.ProjectMembers.Add(new ProjectMember
            {
                CompanyId = 1, ProjectId = 10, UserId = "member-one", AddedByUserId = "admin-one"
            });
            await companyOne.SaveChangesAsync();
        }

        await using (var companyTwo = CreateContext(databaseName, 2))
        {
            companyTwo.ProjectMembers.Add(new ProjectMember
            {
                CompanyId = 2, ProjectId = 20, UserId = "member-two", AddedByUserId = "admin-two"
            });
            await companyTwo.SaveChangesAsync();
        }

        await using var selectedCompany = CreateContext(databaseName, 1);
        var members = await selectedCompany.ProjectMembers.AsNoTracking().ToListAsync();

        Assert.Single(members);
        Assert.Equal("member-one", members[0].UserId);
        Assert.Equal(1, members[0].CompanyId);
    }

    [Fact]
    public async Task ProjectMembers_AddedRowsAreStampedWithSelectedCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var member = new ProjectMember
        {
            CompanyId = 999, ProjectId = 70, UserId = "project-member", AddedByUserId = "manager"
        };

        db.ProjectMembers.Add(member);
        await db.SaveChangesAsync();

        Assert.Equal(7, member.CompanyId);
    }

    [Fact]
    public void ProjectMembers_UpdateOfAnotherCompanyIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreignMember = new ProjectMember
        {
            Id = 12, CompanyId = 9, ProjectId = 90, UserId = "foreign-member", AddedByUserId = "foreign-admin"
        };

        db.Attach(foreignMember);
        db.Entry(foreignMember).Property(x => x.UserId).CurrentValue = "tampered-member";
        db.Entry(foreignMember).Property(x => x.UserId).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task QueryFilter_OnlyReturnsRowsForSelectedCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await SeedRequestAsync(databaseName, 1, "IT-COMPANY-1");
        await SeedRequestAsync(databaseName, 2, "IT-COMPANY-2");

        await using var companyOne = CreateContext(databaseName, 1);
        var visible = await companyOne.ServiceRequests.AsNoTracking().ToListAsync();

        Assert.Single(visible);
        Assert.Equal("IT-COMPANY-1", visible[0].TicketCode);

        await using var companyTwo = CreateContext(databaseName, 2);
        var otherVisible = await companyTwo.ServiceRequests.AsNoTracking().ToListAsync();

        Assert.Single(otherVisible);
        Assert.Equal("IT-COMPANY-2", otherVisible[0].TicketCode);
    }

    [Fact]
    public async Task MissingCompanyScope_HidesTenantRowsAndBlocksWrites()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await SeedRequestAsync(databaseName, 1, "IT-COMPANY-1");

        await using var noCompany = CreateContext(databaseName, null);
        Assert.Empty(await noCompany.ServiceRequests.AsNoTracking().ToListAsync());

        noCompany.ServiceRequests.Add(new ServiceRequest
        {
            TicketCode = "IT-NO-COMPANY",
            RequesterId = "user-without-company",
            Subject = "Must be rejected",
            Description = "Tenant boundary test"
        });

        Assert.Throws<InvalidOperationException>(() => noCompany.SaveChanges(acceptAllChangesOnSuccess: false));
    }

    [Fact]
    public void UpdateOfAnotherCompaniesRow_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var foreignTicket = new ServiceRequest
        {
            Id = 42,
            CompanyId = 1,
            TicketCode = "IT-FOREIGN",
            RequesterId = "user-1",
            Subject = "Original",
            Description = "Tenant boundary test"
        };

        db.Attach(foreignTicket);
        db.Entry(foreignTicket).Property(x => x.Subject).CurrentValue = "Tampered";
        db.Entry(foreignTicket).Property(x => x.Subject).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void DeleteOfAnotherCompaniesRow_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var foreignTicket = new ServiceRequest
        {
            Id = 43,
            CompanyId = 1,
            TicketCode = "IT-FOREIGN-DELETE",
            RequesterId = "user-1",
            Subject = "Foreign row",
            Description = "Tenant boundary test"
        };

        db.Attach(foreignTicket);
        db.Remove(foreignTicket);

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task AddedRows_AreStampedWithSelectedCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var ticket = new ServiceRequest
        {
            CompanyId = 999,
            TicketCode = "IT-COMPANY-STAMP",
            RequesterId = "user-2",
            Subject = "Company stamp test",
            Description = "Tenant boundary test"
        };

        db.ServiceRequests.Add(ticket);
        await db.SaveChangesAsync();

        Assert.Equal(2, ticket.CompanyId);
    }

    [Fact]
    public async Task AsyncSaveChangesOverload_AlsoEnforcesTenantBoundary()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.ServiceRequests.Add(new ServiceRequest
        {
            TicketCode = "IT-ASYNC-NO-COMPANY",
            RequesterId = "user-without-company",
            Subject = "Must be rejected",
            Description = "Tenant boundary test"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => db.SaveChangesAsync(acceptAllChangesOnSuccess: true, CancellationToken.None));
    }

    [Fact]
    public async Task EveryTenantScopedEntity_QueryFilterReturnsOnlySelectedCompanyRows()
    {
        var databaseName = Guid.NewGuid().ToString("N");

        async Task SeedCompanyAsync(int companyId)
        {
            await using var db = CreateContext(databaseName, companyId);
            var project = new WorkProject
            {
                Id = 100 + companyId,
                CompanyId = companyId,
                Name = $"Project {companyId}",
                OwnerId = $"owner-{companyId}",
                DateStart = DateTime.UtcNow.Date
            };
            var message = new PortalDirectMessage
            {
                Id = 200 + companyId,
                CompanyId = companyId,
                SenderId = $"sender-{companyId}",
                RecipientId = $"recipient-{companyId}",
                Body = "tenant filter test"
            };

            db.Projects.Add(project);
            db.ProjectTasks.Add(new ProjectTask
            {
                CompanyId = companyId,
                ProjectId = project.Id,
                Project = project,
                Title = $"Task {companyId}",
                AssigneeId = $"member-{companyId}"
            });
            db.ProjectMembers.Add(new ProjectMember
            {
                CompanyId = companyId,
                ProjectId = project.Id,
                Project = project,
                UserId = $"member-{companyId}",
                AddedByUserId = $"owner-{companyId}"
            });
            db.CompanyModuleSettings.Add(new CompanyModuleSetting
            {
                CompanyId = companyId,
                ModuleKey = "projects",
                Enabled = true
            });
            db.Notifications.Add(new PortalNotification
            {
                CompanyId = companyId,
                UserId = $"member-{companyId}",
                Title = "Test",
                Message = "Tenant filter test"
            });
            db.DirectMessages.Add(message);
            db.MessageAttachments.Add(new PortalMessageAttachment
            {
                CompanyId = companyId,
                MessageId = message.Id,
                Message = message,
                StoredName = $"{Guid.NewGuid():N}.txt",
                OriginalName = "test.txt",
                ContentType = "text/plain",
                SizeBytes = 4
            });
            db.ActivityLogs.Add(new PortalActivityLog
            {
                CompanyId = companyId,
                UserId = $"member-{companyId}",
                ActionKey = "test",
                Description = "Tenant filter test"
            });
            await db.SaveChangesAsync();
        }

        await SeedCompanyAsync(1);
        await SeedCompanyAsync(2);

        await using var selectedCompany = CreateContext(databaseName, 1);
        Assert.Equal(1, await selectedCompany.Projects.CountAsync());
        Assert.Equal(1, await selectedCompany.ProjectTasks.CountAsync());
        Assert.Equal(1, await selectedCompany.ProjectMembers.CountAsync());
        Assert.Equal(1, await selectedCompany.CompanyModuleSettings.CountAsync());
        Assert.Equal(1, await selectedCompany.Notifications.CountAsync());
        Assert.Equal(1, await selectedCompany.DirectMessages.CountAsync());
        Assert.Equal(1, await selectedCompany.MessageAttachments.CountAsync());
        Assert.Equal(1, await selectedCompany.ActivityLogs.CountAsync());

        Assert.All(await selectedCompany.Projects.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.ProjectTasks.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.ProjectMembers.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.CompanyModuleSettings.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.Notifications.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.DirectMessages.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.MessageAttachments.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
        Assert.All(await selectedCompany.ActivityLogs.ToListAsync(), x => Assert.Equal(1, x.CompanyId));
    }

    [Fact]
    public async Task OtherTenantOwnedEntities_AddedRowsAreStampedWithSelectedCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 6);
        var notification = new PortalNotification
        {
            CompanyId = 999, UserId = "member-6", Title = "Tenant stamp",
            Message = "Notification boundary test"
        };
        var message = new PortalDirectMessage
        {
            CompanyId = 999, SenderId = "sender-6", RecipientId = "recipient-6",
            Body = "Direct message boundary test"
        };
        var activity = new PortalActivityLog
        {
            CompanyId = 999, UserId = "member-6", ActionKey = "tenant.test",
            Description = "Activity boundary test"
        };

        db.Notifications.Add(notification);
        db.DirectMessages.Add(message);
        db.ActivityLogs.Add(activity);
        await db.SaveChangesAsync();

        Assert.Equal(6, notification.CompanyId);
        Assert.Equal(6, message.CompanyId);
        Assert.Equal(6, activity.CompanyId);
    }

    [Fact]
    public void ProjectMembers_DeleteOfAnotherCompanyIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreignMember = new ProjectMember
        {
            Id = 13, CompanyId = 9, ProjectId = 90,
            UserId = "foreign-member", AddedByUserId = "foreign-admin"
        };

        db.Attach(foreignMember);
        db.Remove(foreignMember);

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task CrmCustomersAndActivities_AreIsolatedAndStampedByCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var customer = new CrmCustomer
            {
                CompanyId = 999,
                Name = $"Customer {companyId}",
                OwnerUserId = $"owner-{companyId}",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.CrmCustomers.Add(customer);
            await db.SaveChangesAsync();

            var activity = new CrmActivity
            {
                CompanyId = 999,
                CustomerId = customer.Id,
                UserId = $"owner-{companyId}",
                ActivityType = "تماس",
                Summary = $"Activity {companyId}",
                OccurredAt = DateTime.UtcNow
            };
            db.CrmActivities.Add(activity);
            await db.SaveChangesAsync();

            Assert.Equal(companyId, customer.CompanyId);
            Assert.Equal(companyId, activity.CompanyId);
        }

        await using var selected = CreateContext(databaseName, 1);
        var customers = await selected.CrmCustomers.AsNoTracking().ToListAsync();
        var activities = await selected.CrmActivities.AsNoTracking().ToListAsync();

        Assert.Single(customers);
        Assert.Equal("Customer 1", customers[0].Name);
        Assert.Single(activities);
        Assert.Equal("Activity 1", activities[0].Summary);
    }

    [Fact]
    public void CrmCustomer_UpdateFromAnotherCompanyIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 3);
        var foreignCustomer = new CrmCustomer
        {
            Id = 41,
            CompanyId = 4,
            Name = "Foreign customer",
            OwnerUserId = "foreign-owner"
        };

        db.Attach(foreignCustomer);
        db.Entry(foreignCustomer).Property(x => x.Name).CurrentValue = "Tampered";
        db.Entry(foreignCustomer).Property(x => x.Name).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task CrmWritesWithoutCompanyScopeAreBlocked()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.CrmCustomers.Add(new CrmCustomer
        {
            Name = "Must not be saved",
            OwnerUserId = "user-without-company"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }


    [Fact]
    public async Task VoipCalls_AreTenantScopedAndCompanyStamped()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            db.VoipCalls.Add(new VoipCall
            {
                CompanyId = 999,
                Provider = "issabel-asterisk",
                ExternalCallId = $"unique-call-{companyId}",
                CallerNumber = "02111111111",
                CallerNumberNormalized = "02111111111",
                CalledNumber = "02122222222",
                CalledNumberNormalized = "02122222222",
                Direction = "inbound",
                Disposition = "ANSWERED",
                StartedAtUtc = DateTime.UtcNow,
                DurationSeconds = 35
            });
            await db.SaveChangesAsync();
        }

        await using var selected = CreateContext(databaseName, 1);
        var calls = await selected.VoipCalls.AsNoTracking().ToListAsync();
        Assert.Single(calls);
        Assert.Equal(1, calls[0].CompanyId);
        Assert.Equal("unique-call-1", calls[0].ExternalCallId);
    }

    [Fact]
    public async Task VoipCalls_WritesWithoutCompanyScopeAreBlocked()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.VoipCalls.Add(new VoipCall
        {
            ExternalCallId = "no-company",
            CallerNumber = "100",
            CalledNumber = "200",
            StartedAtUtc = DateTime.UtcNow
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }


    [Fact]
    public async Task CrmPriceRequests_AreTenantScopedAndCompanyStamped()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var customer = new CrmCustomer { Name = $"Customer {companyId}", OwnerUserId = $"owner-{companyId}" };
            db.CrmCustomers.Add(customer);
            await db.SaveChangesAsync();
            db.CrmPriceRequests.Add(new CrmPriceRequest
            {
                CompanyId = 999, CustomerId = customer.Id, TrackingCode = $"PR-{companyId}",
                OwnerUserId = $"owner-{companyId}", CreatedByUserId = $"owner-{companyId}",
                Subject = "Test quotation", Status = CrmPriceRequestStatus.Submitted
            });
            await db.SaveChangesAsync();
        }

        await using var selected = CreateContext(databaseName, 1);
        var visible = await selected.CrmPriceRequests.AsNoTracking().ToListAsync();
        Assert.Single(visible);
        Assert.Equal(1, visible[0].CompanyId);
        Assert.Equal("PR-1", visible[0].TrackingCode);
    }

    [Fact]
    public void CrmPriceRequest_UpdateFromAnotherCompanyIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 3);
        var foreignRequest = new CrmPriceRequest
        {
            Id = 41, CompanyId = 4, CustomerId = 1, TrackingCode = "PR-FOREIGN",
            OwnerUserId = "foreign-owner", CreatedByUserId = "foreign-owner", Subject = "Foreign"
        };
        db.Attach(foreignRequest);
        db.Entry(foreignRequest).Property(x => x.Subject).CurrentValue = "Tampered";
        db.Entry(foreignRequest).Property(x => x.Subject).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task CrmPriceRequest_WritesWithoutCompanyScopeAreBlocked()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.CrmPriceRequests.Add(new CrmPriceRequest
        {
            TrackingCode = "PR-NO-COMPANY", CustomerId = 1,
            OwnerUserId = "user", CreatedByUserId = "user", Subject = "Must fail"
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }


    [Fact]
    public void VoipExtensionMapping_UsesUniqueCompanyScopedIndex()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 1);
        var entity = db.Model.FindEntityType(typeof(UserCompanyMembership));
        Assert.NotNull(entity);
        var property = entity!.FindProperty(nameof(UserCompanyMembership.VoipExtension));
        Assert.NotNull(property);
        Assert.Equal(32, property!.GetMaxLength());
        var index = entity.GetIndexes().Single(x =>
            x.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(UserCompanyMembership.CompanyId), nameof(UserCompanyMembership.VoipExtension) }));
        Assert.True(index.IsUnique);
        Assert.Equal("[VoipExtension] IS NOT NULL", index.GetFilter());
    }
    [Fact]
    public async Task VoipOperatorAttribution_UsesOnlyActiveMappingsFromSelectedCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await using (var seed = CreateContext(databaseName, 1))
        {
            seed.Users.AddRange(
                new PortalUser { Id = "operator-one", UserName = "operator-one", DisplayName = "اپراتور شرکت یک" },
                new PortalUser { Id = "operator-two", UserName = "operator-two", DisplayName = "اپراتور شرکت دو" },
                new PortalUser { Id = "inactive-operator", UserName = "inactive-operator", DisplayName = "کاربر غیرفعال" });

            seed.CompanyMemberships.AddRange(
                new UserCompanyMembership { CompanyId = 1, UserId = "operator-one", IsActive = true, VoipExtension = "200" },
                new UserCompanyMembership { CompanyId = 2, UserId = "operator-two", IsActive = true, VoipExtension = "200" },
                new UserCompanyMembership { CompanyId = 1, UserId = "inactive-operator", IsActive = false, VoipExtension = "201" });

            await seed.SaveChangesAsync();
            seed.VoipCalls.AddRange(
                new VoipCall { CompanyId = 1, ExternalCallId = "company-one-call", Extension = "200", Direction = "inbound", Disposition = "ANSWERED", StartedAtUtc = DateTime.UtcNow },
                new VoipCall { CompanyId = 1, ExternalCallId = "unmapped-call", Extension = "201", Direction = "inbound", Disposition = "NO ANSWER", StartedAtUtc = DateTime.UtcNow });
            await seed.SaveChangesAsync();
        }

        await using (var otherCompany = CreateContext(databaseName, 2))
        {
            otherCompany.VoipCalls.Add(new VoipCall
            {
                CompanyId = 2, ExternalCallId = "company-two-call", Extension = "200",
                Direction = "inbound", Disposition = "ANSWERED", StartedAtUtc = DateTime.UtcNow
            });
            await otherCompany.SaveChangesAsync();
        }

        await using var selected = CreateContext(databaseName, 1);
        var extensionOwners = await (
            from membership in selected.CompanyMemberships.AsNoTracking()
            join user in selected.Users.AsNoTracking() on membership.UserId equals user.Id
            where membership.CompanyId == selected.CurrentCompanyId!.Value
                && membership.IsActive
                && membership.VoipExtension != null
            select new { Extension = membership.VoipExtension!, OperatorName = user.DisplayName })
            .ToDictionaryAsync(x => x.Extension, x => x.OperatorName);

        var calls = await selected.VoipCalls.AsNoTracking().ToListAsync();
        Assert.Equal(2, calls.Count);
        Assert.True(extensionOwners.TryGetValue("200", out var operatorName));
        Assert.Equal("اپراتور شرکت یک", operatorName);
        Assert.False(extensionOwners.ContainsKey("201"));
        Assert.DoesNotContain(calls, x => x.ExternalCallId == "company-two-call");
        Assert.Contains(calls, x => x.ExternalCallId == "unmapped-call" && !extensionOwners.ContainsKey(x.Extension!));
    }


    [Fact]
    public async Task CrmTargetGroups_AreTenantScopedAndCompanyStamped()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var group = new CrmTargetGroup
            {
                CompanyId = 999,
                Name = $"Target group {companyId}",
                Description = "Tenant isolation test",
                CriteriaJson = """{"Version":1,"Status":"Lead","DueOnly":false,"StaleOnly":false,"UpcomingOnly":false}""",
                CreatedByUserId = $"admin-{companyId}"
            };
            db.CrmTargetGroups.Add(group);
            await db.SaveChangesAsync();
            Assert.Equal(companyId, group.CompanyId);
        }

        await using var selected = CreateContext(databaseName, 1);
        var visible = await selected.CrmTargetGroups.AsNoTracking().ToListAsync();
        Assert.Single(visible);
        Assert.Equal("Target group 1", visible[0].Name);
    }

    [Fact]
    public void CrmTargetGroup_UpdateFromAnotherCompanyIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 3);
        var foreignGroup = new CrmTargetGroup
        {
            Id = 41,
            CompanyId = 4,
            Name = "Foreign group",
            CriteriaJson = "{}",
            CreatedByUserId = "foreign-admin"
        };

        db.Attach(foreignGroup);
        db.Entry(foreignGroup).Property(x => x.Name).CurrentValue = "Tampered";
        db.Entry(foreignGroup).Property(x => x.Name).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task CrmTargetGroup_WritesWithoutCompanyScopeAreBlocked()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.CrmTargetGroups.Add(new CrmTargetGroup
        {
            Name = "Must not be saved",
            CriteriaJson = "{}",
            CreatedByUserId = "user-without-company"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void CrmTargetGroup_DeleteFromAnotherCompanyIsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 5);
        var foreignGroup = new CrmTargetGroup
        {
            Id = 51,
            CompanyId = 6,
            Name = "Foreign group",
            CriteriaJson = """{"Version":1,"Status":"","DueOnly":false,"StaleOnly":false,"UpcomingOnly":false}""",
            CreatedByUserId = "foreign-admin"
        };

        db.Attach(foreignGroup);
        db.Remove(foreignGroup);

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }



    [Fact]
    public void Personnel_ExternalSourceRecordIdIndex_IsUnique()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 51);
        var entity = db.Model.FindEntityType(typeof(PersonnelRecord));
        Assert.NotNull(entity);
        Assert.Contains(entity!.GetIndexes(), index => index.IsUnique
            && index.Properties.Select(property => property.Name).SequenceEqual(new[] { "CompanyId", "ExternalSource", "ExternalRecordId" }));
    }

    [Fact]
    public void Personnel_ExternalEmployeeCodeIndex_IsUnique()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 52);
        var entity = db.Model.FindEntityType(typeof(PersonnelRecord));
        Assert.NotNull(entity);
        Assert.Contains(entity!.GetIndexes(), index => index.IsUnique
            && index.Properties.Select(property => property.Name).SequenceEqual(new[] { "CompanyId", "ExternalSource", "ExternalEmployeeCode" }));
    }
    private static object[] CreateTenantOwnedEntities(int companyId) =>
    [
        new WorkProject { Id = 701, CompanyId = companyId, Name = "Project", OwnerId = "owner" },
        new ProjectTask { Id = 702, CompanyId = companyId, ProjectId = 701, Title = "Task", AssigneeId = "member" },
        new ProjectMember { Id = 703, CompanyId = companyId, ProjectId = 701, UserId = "member", AddedByUserId = "owner" },
        new CompanyModuleSetting { Id = 704, CompanyId = companyId, ModuleKey = "projects", Enabled = true },
        new PortalNotification { Id = 705, CompanyId = companyId, UserId = "member", Title = "Title", Message = "Message" },
        new PortalDirectMessage { Id = 706, CompanyId = companyId, SenderId = "sender", RecipientId = "recipient", Body = "Body" },
        new PortalMessageAttachment { Id = 707, CompanyId = companyId, MessageId = 706, StoredName = "file.txt", OriginalName = "file.txt" },
        new PortalActivityLog { Id = 708, CompanyId = companyId, UserId = "member", ActionKey = "test", Description = "Description" },
        new VoipCall { Id = 709, CompanyId = companyId, ExternalCallId = "call-709" },
        new CrmCustomer { Id = 710, CompanyId = companyId, Name = "Customer", OwnerUserId = "owner" },
        new CrmActivity { Id = 711, CompanyId = companyId, CustomerId = 710, UserId = "member" },
        new CrmPriceRequest { Id = 712, CompanyId = companyId, TrackingCode = "PR-712", CustomerId = 710, OwnerUserId = "owner", CreatedByUserId = "owner", Subject = "Quote" },
        new CrmTargetGroup { Id = 713, CompanyId = companyId, Name = "Group", CriteriaJson = "{}", CreatedByUserId = "owner" },
        new CorrespondenceRegistry { Id = 714, CompanyId = companyId, Name = "Registry", Code = "MAIN", CreatedByUserId = "owner" },
        new CorrespondenceLetter { Id = 715, CompanyId = companyId, RegistryId = 714, Subject = "Letter", CreatedByUserId = "owner" },
        new CorrespondenceRoute { Id = 716, CompanyId = companyId, LetterId = 715, FromUserId = "owner", ToUserId = "member" },
        new CorrespondenceAttachment { Id = 717, CompanyId = companyId, LetterId = 715, StoredName = "stored.pdf", OriginalName = "letter.pdf", UploadedByUserId = "owner" },
        new UserEquipment { Id = 718, CompanyId = companyId, AssetTag = "ASSET-718", Title = "Laptop", Category = "IT", CreatedByUserId = "owner" },
        new PersonnelRecord { Id = 719, CompanyId = companyId, EmployeeNumber = "EMP-719", FirstName = "Test", LastName = "Personnel" },
        new EmployeeSuggestion { Id = 720, CompanyId = companyId, TrackingCode = "SP-720", Title = "Suggestion", ProblemStatement = "A sufficiently detailed current problem statement.", ProposedSolution = "A sufficiently detailed proposed solution.", SubmittedByUserId = "submitter", LastUpdatedByUserId = "submitter" },
        new SuggestionEvent { Id = 721, CompanyId = companyId, SuggestionId = 720, ActorUserId = "reviewer", EventType = "Reviewed" },
        new SuggestionContributor { Id = 722, CompanyId = companyId, SuggestionId = 720, UserId = "contributor" },
        new SuggestionReviewVote { Id = 723, CompanyId = companyId, SuggestionId = 720, ReviewerUserId = "reviewer", TechnicalScore = 80, EconomicScore = 70, SafetyQualityScore = 90, Recommendation = SuggestionRecommendation.Pilot },
        new CompanySuggestionPolicy { Id = 724, CompanyId = companyId, UpdatedByUserId = "company-admin" },
        new SuggestionAttachment { Id = 725, CompanyId = companyId, SuggestionId = 720, StorageKey = "0123456789abcdef0123456789abcdef", OriginalFileName = "evidence.pdf", ContentType = "application/pdf", Length = 100, Sha256 = new string('A', 64), UploadedByUserId = "submitter" },
        new SuggestionEffectivenessReview { Id = 726, CompanyId = companyId, SuggestionId = 720, ReviewPeriodMonths = 3, DueAtUtc = DateTime.UtcNow.AddMonths(3) }
    ];



    [Fact]
    public async Task Personnel_IsTenantScopedAndCompanyStamped()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var person = new PersonnelRecord
            {
                CompanyId = 999, EmployeeNumber = $"EMP-{companyId}",
                FirstName = "Test", LastName = $"Employee {companyId}"
            };
            db.Personnel.Add(person);
            await db.SaveChangesAsync();
            Assert.Equal(companyId, person.CompanyId);
        }

        await using var selected = CreateContext(databaseName, 1);
        var visible = await selected.Personnel.AsNoTracking().ToListAsync();
        Assert.Single(visible);
        Assert.Equal("EMP-1", visible[0].EmployeeNumber);
    }

    [Fact]
    public void Personnel_WriteWithoutCompanyScopeIsBlocked()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.Personnel.Add(new PersonnelRecord
        {
            EmployeeNumber = "EMP-NO-TENANT", FirstName = "Test", LastName = "User"
        });
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }
    [Fact]
    public async Task Personnel_AssignedEmployeeNumberCannotBeChanged()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 41);
        var person = new PersonnelRecord
        {
            EmployeeNumber = "C41-EMP-000719",
            FirstName = "Test",
            LastName = "Employee"
        };
        db.Personnel.Add(person);
        await db.SaveChangesAsync();

        person.EmployeeNumber = "C41-EMP-000720";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Personnel_CannotBePhysicallyDeleted()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 42);
        var person = new PersonnelRecord
        {
            EmployeeNumber = "C42-EMP-000720",
            FirstName = "Former",
            LastName = "Employee"
        };
        db.Personnel.Add(person);
        await db.SaveChangesAsync();

        db.Personnel.Remove(person);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Personnel_NewTemporaryNumberCanBeFinalizedOnce()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 43);
        var person = new PersonnelRecord
        {
            EmployeeNumber = "__NEW__" + Guid.NewGuid().ToString("N"),
            FirstName = "New",
            LastName = "Employee"
        };
        db.Personnel.Add(person);
        await db.SaveChangesAsync();

        person.EmployeeNumber = "C43-EMP-000721";
        await db.SaveChangesAsync();
        Assert.Equal("C43-EMP-000721", person.EmployeeNumber);
    }

    [Fact]
    public async Task UserEquipment_IsTenantScopedAndCompanyStamped()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var item = new UserEquipment
            {
                CompanyId = 999, AssetTag = $"ASSET-{companyId}", Title = $"Laptop {companyId}",
                Category = "IT", CreatedByUserId = $"owner-{companyId}"
            };
            db.UserEquipment.Add(item);
            await db.SaveChangesAsync();
            Assert.Equal(companyId, item.CompanyId);
        }

        await using var selected = CreateContext(databaseName, 1);
        var visible = await selected.UserEquipment.AsNoTracking().ToListAsync();
        Assert.Single(visible);
        Assert.Equal("ASSET-1", visible[0].AssetTag);
    }

    [Fact]
    public void UserEquipment_WriteWithoutCompanyScopeIsBlocked()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.UserEquipment.Add(new UserEquipment { AssetTag = "ASSET-NO-TENANT", Title = "Laptop", Category = "IT", CreatedByUserId = "user" });
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task EmployeeSuggestions_AreTenantScopedAndAttachmentsStayInCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var suggestion = new EmployeeSuggestion
            {
                CompanyId = companyId,
                TrackingCode = $"SP-{companyId}",
                Title = $"Suggestion {companyId}",
                ProblemStatement = "A sufficiently detailed current problem statement.",
                ProposedSolution = "A sufficiently detailed proposed solution.",
                SubmittedByUserId = $"submitter-{companyId}",
                LastUpdatedByUserId = $"submitter-{companyId}"
            };
            var attachment = new SuggestionAttachment
            {
                CompanyId = 999, StorageKey = Guid.NewGuid().ToString("N"),
                OriginalFileName = "evidence.pdf", ContentType = "application/pdf", Length = 100,
                Sha256 = new string('A', 64), UploadedByUserId = $"submitter-{companyId}"
            };
            suggestion.Attachments.Add(attachment);
            var effectivenessReview = new SuggestionEffectivenessReview
            {
                CompanyId = 999, ReviewPeriodMonths = 3, DueAtUtc = DateTime.UtcNow.AddMonths(3)
            };
            suggestion.EffectivenessReviews.Add(effectivenessReview);
            db.EmployeeSuggestions.Add(suggestion);
            await db.SaveChangesAsync();
            Assert.Equal(companyId, suggestion.CompanyId);
            Assert.Equal(companyId, attachment.CompanyId);
            Assert.Equal(companyId, effectivenessReview.CompanyId);
        }

        await using var selected = CreateContext(databaseName, 1);
        var visible = await selected.EmployeeSuggestions.AsNoTracking().ToListAsync();
        Assert.Single(visible);
        Assert.Equal("SP-1", visible[0].TrackingCode);
    }

    [Fact]
    public void SuggestionEntities_WritesWithoutCompanyScopeAreBlocked()
    {
        var entities = CreateTenantOwnedEntities(companyId: 9)
            .Where(x => x is EmployeeSuggestion or SuggestionEvent or SuggestionContributor or SuggestionReviewVote or SuggestionAttachment or SuggestionEffectivenessReview);
        foreach (var entity in entities)
        {
            using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: null);
            db.Add(entity);
            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        }
    }

    [Fact]
    public async Task CompanySuggestionPolicies_AreTenantScopedAndCompanyStamped()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        foreach (var companyId in new[] { 1, 2 })
        {
            await using var db = CreateContext(databaseName, companyId);
            var policy = new CompanySuggestionPolicy { CompanyId = 999, UpdatedByUserId = $"admin-{companyId}" };
            db.CompanySuggestionPolicies.Add(policy);
            await db.SaveChangesAsync();
            Assert.Equal(companyId, policy.CompanyId);
        }

        await using var selected = CreateContext(databaseName, 1);
        var visible = await selected.CompanySuggestionPolicies.AsNoTracking().ToListAsync();
        Assert.Single(visible);
        Assert.Equal(1, visible[0].CompanyId);
    }

    [Fact]
    public void EveryTenantOwnedEntity_RejectsCrossCompanyUpdate()
    {
        foreach (var entity in CreateTenantOwnedEntities(companyId: 31))
        {
            using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 32);
            db.Attach(entity);
            db.Entry(entity).State = EntityState.Modified;

            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        }
    }

    [Fact]
    public void EveryTenantOwnedEntity_RejectsCrossCompanyDelete()
    {
        foreach (var entity in CreateTenantOwnedEntities(companyId: 41))
        {
            using var db = CreateContext(Guid.NewGuid().ToString("N"), companyId: 42);
            db.Attach(entity);
            db.Remove(entity);

            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        }
    }

}

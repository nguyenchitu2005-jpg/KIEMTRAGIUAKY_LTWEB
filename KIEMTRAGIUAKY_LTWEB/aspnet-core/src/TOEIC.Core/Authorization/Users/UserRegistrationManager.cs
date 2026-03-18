using Abp.Authorization.Users;
using Abp.Domain.Services;
using Abp.IdentityFramework;
using Abp.MultiTenancy;
using Abp.Runtime.Session;
using Abp.UI;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using TOEIC.Authorization.Roles;
using TOEIC.MultiTenancy;

namespace TOEIC.Authorization.Users;

public class UserRegistrationManager : DomainService
{
    public IAbpSession AbpSession { get; set; }

    private readonly TenantManager _tenantManager;
    private readonly UserManager _userManager;
    private readonly RoleManager _roleManager;

    public UserRegistrationManager(
        TenantManager tenantManager,
        UserManager userManager,
        RoleManager roleManager,
        IPasswordHasher<User> passwordHasher)
    {
        _tenantManager = tenantManager;
        _userManager = userManager;
        _roleManager = roleManager;

        AbpSession = NullAbpSession.Instance;
    }

    public async Task<User> RegisterAsync(string name, string surname, string emailAddress, string userName, string plainPassword, bool isEmailConfirmed)
    {
        var tenant = await GetActiveTenantAsync();

        var user = new User
        {
            TenantId = tenant.Id,
            Name = name,
            Surname = surname,
            EmailAddress = emailAddress,
            IsActive = true,
            UserName = userName,
            IsEmailConfirmed = isEmailConfirmed
        };

        user.SetNormalizedNames();

        var defaultRoleNames = await _roleManager.Roles
            .Where(r => r.TenantId == tenant.Id && r.IsDefault)
            .Select(r => r.Name)
            .ToListAsync();

        if (!defaultRoleNames.Any())
        {
            var userRole = await _roleManager.Roles
                .FirstOrDefaultAsync(r => r.TenantId == tenant.Id && r.Name == StaticRoleNames.Tenants.User);

            if (userRole != null)
            {
                defaultRoleNames.Add(userRole.Name);
            }
        }

        await _userManager.InitializeOptionsAsync(tenant.Id);

        CheckErrors(await _userManager.CreateAsync(user, plainPassword));
        await CurrentUnitOfWork.SaveChangesAsync();

        foreach (var roleName in defaultRoleNames.Distinct())
        {
            CheckErrors(await _userManager.AddToRoleAsync(user, roleName));
        }

        await CurrentUnitOfWork.SaveChangesAsync();

        return user;
    }

    private async Task<Tenant> GetActiveTenantAsync()
    {
        if (AbpSession.TenantId.HasValue)
        {
            return await GetActiveTenantAsync(AbpSession.TenantId.Value);
        }

        var defaultTenant = await _tenantManager.FindByTenancyNameAsync(AbpTenantBase.DefaultTenantName);
        if (defaultTenant == null)
        {
            throw new InvalidOperationException("Default tenant was not found for self registration.");
        }

        if (!defaultTenant.IsActive)
        {
            throw new UserFriendlyException(L("TenantIsNotActive", defaultTenant.TenancyName));
        }

        return defaultTenant;
    }

    private async Task<Tenant> GetActiveTenantAsync(int tenantId)
    {
        var tenant = await _tenantManager.FindByIdAsync(tenantId);
        if (tenant == null)
        {
            throw new UserFriendlyException(L("UnknownTenantId{0}", tenantId));
        }

        if (!tenant.IsActive)
        {
            throw new UserFriendlyException(L("TenantIdIsNotActive{0}", tenantId));
        }

        return tenant;
    }

    protected virtual void CheckErrors(IdentityResult identityResult)
    {
        identityResult.CheckErrors(LocalizationManager);
    }
}

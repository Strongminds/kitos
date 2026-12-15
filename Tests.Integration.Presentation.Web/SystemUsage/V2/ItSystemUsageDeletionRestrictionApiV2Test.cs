using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Core.DomainModel.Organization;
using Newtonsoft.Json.Linq;
using Presentation.Web.Models.API.V2.Request.SystemUsage;
using Tests.Integration.Presentation.Web.Tools;
using Tests.Integration.Presentation.Web.Tools.External;
using Tests.Toolkit.Extensions;
using Xunit;

namespace Tests.Integration.Presentation.Web.SystemUsage.V2;

public class ItSystemUsageDeletionRestrictionApiV2Test : BaseTest
{
    [Fact]
    public async Task DeletionRestriction_DefaultsToOff_AndCanBeToggledByOwningLocalAdmin()
    {
        var organization = await CreateOrganizationAsync();
        var (_, _, localAdmin) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.LocalAdmin, organization.Uuid);
        var (_, _, editorToken) = await HttpApi.CreateUserAndGetToken(
            CreateEmail(), OrganizationRole.SystemModuleAdmin, organization.Uuid, apiAccess: true);
        var system = await CreateItSystemAsync(organization.Uuid);
        var usage = await TakeSystemIntoUsageAsync(system.Uuid, organization.Uuid);

        Assert.False(await GetRestrictionAsync(organization.Uuid, localAdmin));
        Assert.True((await ItSystemUsageV2Helper.GetCollectionPermissionsAsync(editorToken, organization.Uuid)).Delete);
        Assert.True((await ItSystemUsageV2Helper.GetPermissionsAsync(editorToken, usage.Uuid)).Delete);

        await SetRestrictionAsync(organization.Uuid, localAdmin, enabled: true);

        Assert.True(await GetRestrictionAsync(organization.Uuid, localAdmin));
        var collectionPermissions = await ItSystemUsageV2Helper.GetCollectionPermissionsAsync(editorToken, organization.Uuid);
        Assert.True(collectionPermissions.Create);
        Assert.False(collectionPermissions.Delete);
        var permissions = await ItSystemUsageV2Helper.GetPermissionsAsync(editorToken, usage.Uuid);
        Assert.True(permissions.Read);
        Assert.True(permissions.Modify);
        Assert.False(permissions.Delete);

        await SetRestrictionAsync(organization.Uuid, localAdmin, enabled: false);

        Assert.False(await GetRestrictionAsync(organization.Uuid, localAdmin));
        Assert.True((await ItSystemUsageV2Helper.GetCollectionPermissionsAsync(editorToken, organization.Uuid)).Delete);
        using var deletion = await ItSystemUsageV2Helper.SendDeleteAsync(editorToken, usage.Uuid);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
    }

    [Fact]
    public async Task DeletionRestriction_CanBeChangedByGlobalAdmin_ButNotByEditorOrOtherLocalAdmin()
    {
        var organization = await CreateOrganizationAsync();
        var otherOrganization = await CreateOrganizationAsync();
        var globalAdmin = await HttpApi.GetCookieAsync(OrganizationRole.GlobalAdmin);
        var (_, _, editor) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.SystemModuleAdmin, organization.Uuid);
        var (otherAdminUuid, _, otherLocalAdmin) = await HttpApi.CreateUserAndLogin(
            CreateEmail(), OrganizationRole.LocalAdmin, otherOrganization.Uuid);
        using var assignment = await HttpApi.SendAssignRoleToUserAsync(
            otherAdminUuid, OrganizationRole.SystemModuleAdmin, organization.Uuid);
        Assert.True(assignment.IsSuccessStatusCode);
        await SetRestrictionAsync(organization.Uuid, globalAdmin, enabled: true);

        using var editorResponse = await SendSetRestrictionAsync(organization.Uuid, editor, enabled: false);
        using var otherAdminResponse = await SendSetRestrictionAsync(organization.Uuid, otherLocalAdmin, enabled: false);

        Assert.Equal(HttpStatusCode.Forbidden, editorResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, otherAdminResponse.StatusCode);
        Assert.True(await GetRestrictionAsync(organization.Uuid, globalAdmin));
        Assert.False(await GetRestrictionAsync(otherOrganization.Uuid, globalAdmin));
    }

    [Theory]
    [InlineData(OrganizationRole.LocalAdmin, true, HttpStatusCode.NoContent)]
    [InlineData(OrganizationRole.GlobalAdmin, false, HttpStatusCode.NoContent)]
    [InlineData(OrganizationRole.LocalAdmin, false, HttpStatusCode.Forbidden)]
    public async Task Delete_WithRestriction_UsesTheRoleInTheUsageOrganization(
        OrganizationRole role, bool belongsToUsageOrganization, HttpStatusCode expectedStatus)
    {
        var usageOrganization = await CreateOrganizationAsync();
        var systemOrganization = await CreateOrganizationAsync();
        var system = await CreateItSystemAsync(systemOrganization.Uuid);
        var usage = await TakeSystemIntoUsageAsync(system.Uuid, usageOrganization.Uuid);
        var globalAdmin = await HttpApi.GetCookieAsync(OrganizationRole.GlobalAdmin);
        await SetRestrictionAsync(usageOrganization.Uuid, globalAdmin, enabled: true);

        var actorOrganization = belongsToUsageOrganization ? usageOrganization : systemOrganization;
        var (actorUuid, _, token) = await HttpApi.CreateUserAndGetToken(CreateEmail(), role, actorOrganization.Uuid, apiAccess: true);
        if (role == OrganizationRole.LocalAdmin && !belongsToUsageOrganization)
        {
            using var assignment = await HttpApi.SendAssignRoleToUserAsync(
                actorUuid, OrganizationRole.SystemModuleAdmin, usageOrganization.Uuid);
            Assert.True(assignment.IsSuccessStatusCode);
        }

        var permissions = await ItSystemUsageV2Helper.GetCollectionPermissionsAsync(token, usageOrganization.Uuid);
        Assert.Equal(expectedStatus == HttpStatusCode.NoContent, permissions.Delete);

        using var deletion = await ItSystemUsageV2Helper.SendDeleteAsync(token, usage.Uuid);

        Assert.Equal(expectedStatus, deletion.StatusCode);
    }

    [Fact]
    public async Task DeleteAndArchive_WithRestriction_RejectEditorAndPreserveUsage()
    {
        var organization = await CreateOrganizationAsync();
        var system = await CreateItSystemAsync(organization.Uuid);
        var usage = await TakeSystemIntoUsageAsync(system.Uuid, organization.Uuid);
        var (_, _, editorToken) = await HttpApi.CreateUserAndGetToken(
            CreateEmail(), OrganizationRole.SystemModuleAdmin, organization.Uuid, apiAccess: true);
        var (_, _, editorCookie) = await HttpApi.CreateUserAndLogin(
            CreateEmail(), OrganizationRole.SystemModuleAdmin, organization.Uuid);
        var globalAdmin = await HttpApi.GetCookieAsync(OrganizationRole.GlobalAdmin);
        await SetRestrictionAsync(organization.Uuid, globalAdmin, enabled: true);

        using var externalDeletion = await ItSystemUsageV2Helper.SendDeleteAsync(editorToken, usage.Uuid);
        Assert.Equal(HttpStatusCode.Forbidden, externalDeletion.StatusCode);

        var internalDeleteUrl = TestEnvironment.CreateUrl(
            $"api/v2/internal/it-system-usages/system/{system.Uuid}/organization/{organization.Uuid}");
        using var internalDeletion = await HttpApi.DeleteWithCookieAsync(internalDeleteUrl, editorCookie);
        Assert.Equal(HttpStatusCode.Forbidden, internalDeletion.StatusCode);

        var archiveRequest = new CreateItSystemUsageArchiveRequestDTO
        {
            ArchivingDate = DateTime.UtcNow.Date,
            Note = A<string>()
        };
        using var archive = await ItSystemUsageV2Helper.SendArchiveAsync(editorToken, usage.Uuid, archiveRequest);
        Assert.Equal(HttpStatusCode.Forbidden, archive.StatusCode);

        using var activeUsage = await ItSystemUsageV2Helper.SendGetSingleAsync(editorToken, usage.Uuid);
        Assert.Equal(HttpStatusCode.OK, activeUsage.StatusCode);
    }

    private static Uri RestrictionUrl(Guid organizationUuid) =>
        TestEnvironment.CreateUrl($"api/v2/internal/organizations/{organizationUuid}/system-usage-deletion-restriction");

    private static Task<HttpResponseMessage> SendSetRestrictionAsync(Guid organizationUuid, Cookie cookie, bool enabled) =>
        HttpApi.PatchWithCookieAsync(RestrictionUrl(organizationUuid), cookie, new { restrictSystemUsageDeletion = enabled });

    private static async Task SetRestrictionAsync(Guid organizationUuid, Cookie cookie, bool enabled)
    {
        using var response = await SendSetRestrictionAsync(organizationUuid, cookie, enabled);
        Assert.True(response.IsSuccessStatusCode, $"Updating the deletion restriction returned {response.StatusCode}.");
    }

    private static async Task<bool> GetRestrictionAsync(Guid organizationUuid, Cookie cookie)
    {
        using var response = await HttpApi.GetWithCookieAsync(RestrictionUrl(organizationUuid), cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JObject.Parse(await response.Content.ReadAsStringAsync());
        var restriction = body["restrictSystemUsageDeletion"];
        Assert.NotNull(restriction);
        Assert.Equal(JTokenType.Boolean, restriction.Type);
        return restriction.Value<bool>();
    }
}

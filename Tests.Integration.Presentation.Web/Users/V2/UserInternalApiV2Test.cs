using System.Collections.Generic;
using System.Linq;
using System.Net;
using Core.DomainModel.Organization;
using System.Threading.Tasks;
using Presentation.Web.Models.API.V2.Internal.Response.User;
using Presentation.Web.Models.API.V2.Request.User;
using Tests.Integration.Presentation.Web.Tools;
using Tests.Integration.Presentation.Web.Tools.Internal.Users;
using Xunit;
using System;
using Presentation.Web.Models.API.V2.Internal.Request.User;
using Presentation.Web.Models.API.V2.Request.OrganizationUnit;
using Presentation.Web.Models.API.V2.Response.Organization;
using Tests.Integration.Presentation.Web.Tools.External;
using Presentation.Web.Models.API.V2.Types.Organization;

namespace Tests.Integration.Presentation.Web.Users.V2
{
    public class UserInternalApiV2Test : BaseTest
    {
        [Fact]
        public async Task Can_Create_User()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var userRequest = CreateCreateUserRequest();

            //Act
            var createResponse = await UsersV2Helper.CreateUser(organization.Uuid, userRequest);

            //Assert
            AssertUserEqualsCreateRequest(userRequest, createResponse);

            var getResponse = await UsersV2Helper.GetUser(organization.Uuid, createResponse.Uuid);
            AssertUserEqualsCreateRequest(userRequest, getResponse);
        }

        [Fact]
        public async Task Can_Send_User_Notification()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var user = await CreateUserAsync(organization.Uuid);

            //Act
            var response = await UsersV2Helper.SendNotification(organization.Uuid, user.Uuid);

            //Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Theory]
        [InlineData(OrganizationRole.ContractModuleAdmin)]
        [InlineData(OrganizationRole.SystemModuleAdmin)]
        [InlineData(OrganizationRole.OrganizationModuleAdmin)]
        [InlineData(OrganizationRole.LocalAdmin)]
        [InlineData(OrganizationRole.GlobalAdmin)]
        public async Task Can_Get_User_Collection_Permissions(OrganizationRole role)
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var (_, _, cookie) = await HttpApi.CreateUserAndLogin(CreateEmail(), role, organization.Uuid);

            //Act
            var response = await UsersV2Helper.GetUserCollectionPermissions(organization.Uuid, cookie);

            //Assert
            var isLocalOrGlobal = role is OrganizationRole.GlobalAdmin or OrganizationRole.LocalAdmin;
            var isOrgAdmin = role is OrganizationRole.OrganizationModuleAdmin;
            Assert.Equal(isLocalOrGlobal || isOrgAdmin, response.Create);
            Assert.True(response.Modify.CanModifyAny);
            Assert.Equal(isLocalOrGlobal || isOrgAdmin, response.Modify.ModifyProperties);
            Assert.Equal(isLocalOrGlobal || role is OrganizationRole.ContractModuleAdmin, response.Modify.ModifyContractRole);
            Assert.Equal(isLocalOrGlobal || isOrgAdmin, response.Modify.ModifyOrganizationRole);
            Assert.Equal(isLocalOrGlobal || role is OrganizationRole.SystemModuleAdmin, response.Modify.ModifySystemRole);
            Assert.Equal(isLocalOrGlobal, response.Delete);
        }

        [Fact]
        public async Task Can_Update_User()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var (_, _, token) = await HttpApi.CreateUserAndGetToken(CreateEmail(), OrganizationRole.GlobalAdmin, organization.Uuid, true);
            var user = await CreateUserAsync(organization.Uuid);

            var units = await OrganizationUnitV2Helper.GetOrganizationUnitsAsync(token, organization.Uuid);
            var parentUnit = Assert.Single(units);

            var unitRequest = A<CreateOrganizationUnitRequestDTO>();
            unitRequest.ParentUuid = parentUnit.Uuid;
            var unit = await OrganizationUnitV2Helper.CreateUnitAsync(organization.Uuid, unitRequest);

            //Act
            var updateRequest = A<UpdateUserRequestDTO>();
            updateRequest.DefaultOrganizationUnitUuid = unit.Uuid;
            updateRequest.Email = CreateEmail();
            updateRequest.Roles = new List<OrganizationRoleChoice> { OrganizationRoleChoice.LocalAdmin };
            var response = await UsersV2Helper.UpdateUser(organization.Uuid, user.Uuid, updateRequest);

            //Assert
            AssertUserEqualsUpdateRequest(updateRequest, response, unit.Uuid);

            var getResponse = await UsersV2Helper.GetUser(organization.Uuid, response.Uuid);
            AssertUserEqualsUpdateRequest(updateRequest, getResponse, unit.Uuid);
        }

        [Fact]
        public async Task Can_Patch_Roles_To_Add_Existing_User_As_Local_Admin()
        {
            var source = await CreateOrganizationAsync();
            var destination = await CreateOrganizationAsync();
            var user = await CreateUserWithRoleAsync(source.Uuid, OrganizationRoleChoice.ContractModuleAdmin);
            var (_, _, cookie) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.LocalAdmin, destination.Uuid);
            var before = await UsersV2Helper.GetUserByEmail(destination.Uuid, user.Email!, cookie);
            Assert.Equal(user.Uuid, before.Uuid);
            Assert.False(before.IsPartOfCurrentOrganization);

            var roles = new[] { OrganizationRoleChoice.User };
            var response = await UsersV2Helper.UpdateUser(destination.Uuid, user.Uuid, new { Roles = roles }, cookie);

            Assert.Equal(user.Uuid, response.Uuid);
            AssertUserRoles(roles, response.Roles);
            var destinationUser = await UsersV2Helper.GetUser(destination.Uuid, user.Uuid);
            AssertUserRoles(roles, destinationUser.Roles);
            var sourceUser = await UsersV2Helper.GetUser(source.Uuid, user.Uuid);
            AssertUserRoles(user.Roles, sourceUser.Roles);
        }

        [Fact]
        public async Task Cannot_Add_Readable_User_Without_Permission_To_Create_Users_In_Destination()
        {
            var source = await CreateOrganizationAsync();
            var destination = await CreateOrganizationAsync();
            var user = await CreateUserWithRoleAsync(source.Uuid, OrganizationRoleChoice.User);
            var (callerUuid, credentials, _) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.User, source.Uuid);
            await UsersV2Helper.UpdateUser(destination.Uuid, callerUuid, new { Roles = new[] { OrganizationRoleChoice.SystemModuleAdmin } });
            var cookie = await HttpApi.GetCookieAsync(credentials);

            // The caller shares the source organization and can assign this role in the destination.
            using var response = await UsersV2Helper.PatchUserAsync(destination.Uuid, user.Uuid, x => x.Roles,
                new[] { OrganizationRoleChoice.SystemModuleAdmin }, cookie);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            var destinationUser = await UsersV2Helper.GetUserByEmail(destination.Uuid, user.Email!);
            Assert.False(destinationUser.IsPartOfCurrentOrganization);
        }

        [Theory]
        [InlineData(OrganizationRole.SystemModuleAdmin, false, new[] { OrganizationRoleChoice.SystemModuleAdmin })]
        [InlineData(OrganizationRole.LocalAdmin, false, new[] { OrganizationRoleChoice.User, OrganizationRoleChoice.RightsHolderAccess })]
        [InlineData(OrganizationRole.LocalAdmin, false, new OrganizationRoleChoice[] { })]
        [InlineData(OrganizationRole.LocalAdmin, true, new[] { OrganizationRoleChoice.User })]
        public async Task Patch_Existing_User_From_Another_Organization_Rejects_Invalid_Membership_Request(
            OrganizationRole callerRole, bool changesProfile, OrganizationRoleChoice[] roles)
        {
            var source = await CreateOrganizationAsync();
            var destination = await CreateOrganizationAsync();
            var user = await CreateUserWithRoleAsync(source.Uuid, OrganizationRoleChoice.ContractModuleAdmin);
            var (_, _, cookie) = await HttpApi.CreateUserAndLogin(CreateEmail(), callerRole, destination.Uuid);

            using var response = changesProfile
                ? await UsersV2Helper.PatchUserAsync(destination.Uuid, user.Uuid, cookie,
                    new KeyValuePair<string, object>(nameof(UpdateUserRequestDTO.Roles), roles),
                    new KeyValuePair<string, object>(nameof(UpdateUserRequestDTO.FirstName), CreateName()))
                : await UsersV2Helper.PatchUserAsync(destination.Uuid, user.Uuid, x => x.Roles, roles, cookie);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            var destinationUser = await UsersV2Helper.GetUserByEmail(destination.Uuid, user.Email!);
            Assert.False(destinationUser.IsPartOfCurrentOrganization);
            var sourceUser = await UsersV2Helper.GetUser(source.Uuid, user.Uuid);
            Assert.Equal(user.FirstName, sourceUser.FirstName);
            AssertUserRoles(user.Roles, sourceUser.Roles);
        }

        private void AssertUserEqualsCreateRequest(CreateUserRequestDTO request, UserResponseDTO response)
        {
            Assert.Equal(request.Email, response.Email);
            Assert.Equal(request.FirstName, response.FirstName);
            Assert.Equal(request.LastName, response.LastName);

            AssertBaseUserRequestMatches(request, response);
        }

        [Fact]
        public async Task Can_Get_User_With_Existing_Email_In_Other_Orgs()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var organization2 = await CreateOrganizationAsync();
            var user = await CreateUserAsync(organization.Uuid);

            //Act
            var response = await UsersV2Helper.GetUserByEmail(organization2.Uuid, user.Email!);

            //Assert
            Assert.Equal(user.Uuid, response.Uuid);
        }

        [Fact]
        public async Task Receive_Error_If_Try_To_Copy_Roles_From_User_To_Itself()
        {
            var organization = await CreateOrganizationAsync();
            var user = await CreateUserAsync(organization.Uuid);
            var response = await UsersV2Helper.CopyRoles(organization.Uuid, user.Uuid, user.Uuid,
                A<MutateUserRightsRequestDTO>());

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Can_Copy_User_Roles()
        {
            var organization = await CreateOrganizationAsync();
            var fromUser = await CreateUserAsync(organization.Uuid);
            var toUser = await CreateUserAsync(organization.Uuid);
            var request = A<MutateUserRightsRequestDTO>();
            //Act
            var result = await UsersV2Helper.CopyRoles(organization.Uuid, fromUser.Uuid, toUser.Uuid, request);

            Assert.Equal(HttpStatusCode.OK, result.StatusCode);

        }

        [Fact]
        public async Task Copy_Roles_Ignores_Existing_Roles()
        {
            var organization = await CreateOrganizationAsync();
            var fromUser = await CreateUserAsync(organization.Uuid);
            var toUser = await CreateUserAsync(organization.Uuid);
            var request = A<MutateUserRightsRequestDTO>();
            await UsersV2Helper.CopyRoles(organization.Uuid, fromUser.Uuid, toUser.Uuid, request);

            var repeatedRequestResult =
                await UsersV2Helper.CopyRoles(organization.Uuid, fromUser.Uuid, toUser.Uuid, request);

            Assert.Equal(HttpStatusCode.OK, repeatedRequestResult.StatusCode);

        }

        [Fact]
        public async Task Can_Transfer_User_Roles()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var fromUser = await CreateUserAsync(organization.Uuid);
            var toUser = await CreateUserAsync(organization.Uuid);
            var request = A<MutateUserRightsRequestDTO>();
            //Act
            var result = await UsersV2Helper.TransferRoles(organization.Uuid, fromUser.Uuid, toUser.Uuid, request);
            //Assert
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        }

        [Fact]
        public async Task DeletionReview_Returns_Mixed_Batch_And_Refreshes_After_Transfer()
        {
            var organization = await CreateOrganizationAsync();
            var otherOrganization = await CreateOrganizationAsync();
            var assignedUser = await CreateUserAsync(organization.Uuid);
            var unassignedUser = await CreateUserAsync(organization.Uuid);
            var otherUser = await CreateUserAsync(otherOrganization.Uuid);
            var unknownUuid = Guid.NewGuid();
            await UsersV2Helper.UpdateUser(otherOrganization.Uuid, assignedUser.Uuid,
                new { Roles = new[] { OrganizationRoleChoice.User } });
            var localAssignment = await AssignReviewUnitRole(organization.Uuid, assignedUser.Uuid);
            await AssignReviewUnitRole(otherOrganization.Uuid, assignedUser.Uuid);
            var (_, _, cookie) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.LocalAdmin, organization.Uuid);

            var review = await GetDeletionReview(organization.Uuid, cookie,
                assignedUser.Uuid, unassignedUser.Uuid, assignedUser.Uuid, otherUser.Uuid, unknownUuid, unknownUuid);

            Assert.Equal(new[] { otherUser.Uuid, unknownUuid }, review.MissingUserUuids);
            Assert.Collection(review.Users,
                assigned =>
                {
                    Assert.Equal(assignedUser.Uuid, assigned.UserUuid);
                    Assert.Equal($"{assignedUser.FirstName} {assignedUser.LastName}", assigned.DisplayName);
                    var assignment = Assert.Single(assigned.UnitRights);
                    Assert.Equal(localAssignment.UnitUuid, assignment.EntityUuid);
                    Assert.Equal(localAssignment.UnitName, assignment.EntityName);
                    Assert.Equal(localAssignment.RoleUuid, assignment.RoleUuid);
                    Assert.Equal(localAssignment.RoleName, assignment.RoleName);
                    Assert.True(assignment.RoleId > 0);
                },
                unassigned =>
                {
                    Assert.Equal(unassignedUser.Uuid, unassigned.UserUuid);
                    AssertNoDeletionReviewAssignments(unassigned);
                });

            var selected = Assert.Single(review.Users[0].UnitRights);
            using var transfer = await UsersV2Helper.TransferRoles(organization.Uuid, assignedUser.Uuid, unassignedUser.Uuid,
                new MutateUserRightsRequestDTO
                {
                    UnitRights = [new MutateRightRequestDTO
                    {
                        UserUuid = assignedUser.Uuid, EntityUuid = selected.EntityUuid, RoleId = selected.AssignmentId
                    }]
                });
            Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);

            var refreshed = await GetDeletionReview(organization.Uuid, cookie, assignedUser.Uuid);
            Assert.Empty(refreshed.MissingUserUuids);
            AssertNoDeletionReviewAssignments(Assert.Single(refreshed.Users));
        }

        [Fact]
        public async Task DeletionReview_Requires_Local_Administrator_In_Requested_Organization()
        {
            var organization = await CreateOrganizationAsync();
            var otherOrganization = await CreateOrganizationAsync();
            var user = await CreateUserAsync(organization.Uuid);
            var (_, _, cookie) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.LocalAdmin, otherOrganization.Uuid);

            using var response = await UsersV2Helper.ReviewDeletion(organization.Uuid, cookie, user.Uuid);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        private static async Task<UserDeletionReviewResponseDTO> GetDeletionReview(
            Guid organizationUuid, Cookie cookie, params Guid[] userUuids)
        {
            using var response = await UsersV2Helper.ReviewDeletion(organizationUuid, cookie, userUuids);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.ReadResponseBodyAsAsync<UserDeletionReviewResponseDTO>();
        }

        private static async Task<(Guid UnitUuid, string UnitName, Guid RoleUuid, string RoleName)> AssignReviewUnitRole(
            Guid organizationUuid, Guid userUuid)
        {
            var token = await HttpApi.GetTokenAsync(OrganizationRole.GlobalAdmin);
            var unit = Assert.Single(await OrganizationUnitV2Helper.GetOrganizationUnitsAsync(token.Token, organizationUuid));
            var roles = await OptionV2ApiHelper.GetOptionsAsync(OptionV2ApiHelper.ResourceName.OrganizationUnitTypes,
                organizationUuid, 1, 0);
            var role = Assert.Single(roles);
            using var response = await OrganizationUnitV2Helper.SendCreateRoleAssignmentAsync(organizationUuid, unit.Uuid,
                new CreateOrganizationUnitRoleAssignmentRequestDTO { UserUuid = userUuid, RoleUuid = role.Uuid });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (unit.Uuid, unit.Name, role.Uuid, role.Name);
        }

        private static void AssertNoDeletionReviewAssignments(UserDeletionReviewUserResponseDTO user)
        {
            Assert.Empty(user.UnitRights);
            Assert.Empty(user.SystemRights);
            Assert.Empty(user.ContractRights);
            Assert.Empty(user.DataProcessingRights);
        }

        [Fact]
        public async Task Can_Delete_User()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var organization2 = await CreateOrganizationAsync();
            var userRequest = CreateCreateUserRequest();
            var user = await UsersV2Helper.CreateUser(organization.Uuid, userRequest);
            var userUpdateRequest = new
            {
                Roles = new List<OrganizationRoleChoice> { OrganizationRoleChoice.User }
            };
            var userInOrg2 = await UsersV2Helper.UpdateUser(organization2.Uuid, user.Uuid, userUpdateRequest);

            Assert.Equal(user.Uuid, userInOrg2.Uuid);

            //Act
            _ = await UsersV2Helper.DeleteUserAndVerifyStatusCode(organization.Uuid, user.Uuid);

            //Assert
            var userInOrg2AfterDeletion = await UsersV2Helper.GetUserByEmail(organization2.Uuid, user.Email!);
            Assert.Equal(userInOrg2.Uuid, userInOrg2AfterDeletion.Uuid);

            var deletedUser = await UsersV2Helper.GetUserByEmail(organization.Uuid, user.Email!);
            Assert.False(deletedUser.IsPartOfCurrentOrganization);
        }

        [Fact]
        public async Task Can_Delete_User_In_All_Orgs()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var organization2 = await CreateOrganizationAsync();
            var userRequest = CreateCreateUserRequest();
            var user = await UsersV2Helper.CreateUser(organization.Uuid, userRequest);
            var userUpdateRequest = new
            {
                Roles = new List<OrganizationRoleChoice> { OrganizationRoleChoice.User }
            };
            var userInOrg2 = await UsersV2Helper.UpdateUser(organization2.Uuid, user.Uuid, userUpdateRequest);

            Assert.Equal(user.Uuid, userInOrg2.Uuid);

            //Act
            await UsersV2Helper.DeleteUserGlobally(user.Uuid);

            //Assert
            var userOrg1 = await UsersV2Helper.GetUserByEmail(organization.Uuid, user.Email!);
            Assert.Null(userOrg1);
            var userOrg2 = await UsersV2Helper.GetUserByEmail(organization2.Uuid, user.Email!);
            Assert.Null(userOrg2);
        }

        [Fact]
        public async Task Delete_User_Returns_Not_Found_If_Invalid_Org_Uuid()
        {
            var organization = await CreateOrganizationAsync();
            var user = await UsersV2Helper.CreateUser(organization.Uuid, CreateCreateUserRequest());
            var invalidOrgUuid = new Guid();

            _ = await UsersV2Helper.DeleteUserAndVerifyStatusCode(invalidOrgUuid, user.Uuid, null, HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Delete_User_Returns_Not_Found_If_Invalid_User_Uuid()
        {
            var organization = await CreateOrganizationAsync();
            var invalidUserUuid = new Guid();

            _ = await UsersV2Helper.DeleteUserAndVerifyStatusCode(organization.Uuid, invalidUserUuid, null, HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Can_Get_Any_User()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var userRequest = CreateCreateUserRequest();
            var user = await UsersV2Helper.CreateUser(organization.Uuid, userRequest);

            //Act
            var users = await UsersV2Helper.GetUsers(user.Email!);

            //Assert
            var responseUser = Assert.Single(users);
            Assert.Equal(user.Uuid, responseUser.Uuid);
        }

        [Fact]
        public async Task Can_Get_User_Organizations()
        {
            //Arrange
            var organization = await CreateOrganizationAsync();
            var userRequest = CreateCreateUserRequest();
            var user = await UsersV2Helper.CreateUser(organization.Uuid, userRequest);

            //Act
            var organizations = await UsersV2Helper.GetUserOrganization(user.Uuid);

            //Assert
            var responseOrg = Assert.Single(organizations);
            Assert.Equal(organization.Uuid, responseOrg.Uuid);
            Assert.Equal(organization.Name, responseOrg.Name);
        }

        [Fact]
        public async Task Can_Get_Global_Admins()
        {
            var globalAdmins = await UsersV2Helper.GetGlobalAdmins();

            Assert.NotEmpty(globalAdmins);
        }

        [Theory]
        [InlineData(OrganizationRole.User)]
        [InlineData(OrganizationRole.LocalAdmin)]
        [InlineData(OrganizationRole.GlobalAdmin)]
        public async Task Can_Only_Create_Global_Admin_As_Global_Admin(OrganizationRole role)
        {
            var (_, user) = await CreateOrgAndUser();

            var response = await UsersV2Helper.AddGlobalAdmin(user.Uuid, role);

            var isGlobalAdmin = role == OrganizationRole.GlobalAdmin;
            Assert.Equal(isGlobalAdmin, response.IsSuccessStatusCode);
        }

        [Theory]
        [InlineData(OrganizationRole.User)]
        [InlineData(OrganizationRole.LocalAdmin)]
        [InlineData(OrganizationRole.GlobalAdmin)]
        public async Task Can_Only_Remove_Global_Admin_As_Global_Admin(OrganizationRole role)
        {
            var (_, user) = await CreateOrgAndUser();
            await UsersV2Helper.AddGlobalAdmin(user.Uuid);
            var cookie = await HttpApi.GetCookieAsync(role);

            var response = await UsersV2Helper.RemoveGlobalAdmin(user.Uuid, cookie);

            var isGlobalAdmin = role == OrganizationRole.GlobalAdmin;
            Assert.Equal(isGlobalAdmin, response.IsSuccessStatusCode);
        }

        [Fact]
        public async Task Cannot_Remove_Yourself_As_Global_Admin()
        {
            var (userUuid, _, cookie) = await HttpApi.CreateUserAndLogin(CreateEmail(), OrganizationRole.GlobalAdmin, DefaultOrgUuid);

            var response = await UsersV2Helper.RemoveGlobalAdmin(userUuid, cookie);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Can_Get_Local_Admins()
        {
            var localAdmins = await UsersV2Helper.GetLocalAdmins();
            Assert.NotEmpty(localAdmins);
        }

        [Fact]
        public async Task Can_Add_Local_Admin()
        {
            var org = await CreateOrganizationAsync();
            var regularUser = await CreateUserWithRoleAsync(org.Uuid, OrganizationRoleChoice.User);

            var result = await UsersV2Helper.AddLocalAdmin(org.Uuid, regularUser.Uuid);

            var localAdminsAfter = await UsersV2Helper.GetLocalAdmins();
            Assert.True(result.IsSuccessStatusCode);
            Assert.Contains(regularUser.Uuid, localAdminsAfter.Select(x => x.Uuid));
        }

        [Fact]
        public async Task Can_Remove_Local_Admin()
        {
            var org = await CreateOrganizationAsync();
            var localAdmin = await CreateUserWithRoleAsync(org.Uuid, OrganizationRoleChoice.LocalAdmin);

            var result = await UsersV2Helper.RemoveLocalAdmin(org.Uuid, localAdmin.Uuid);

            var localAdminsAfter = await UsersV2Helper.GetLocalAdmins();
            Assert.True(result.IsSuccessStatusCode);
            Assert.DoesNotContain(localAdmin.Uuid, localAdminsAfter.Select(x => x.Uuid));
        }

        [Theory]
        [InlineData(OrganizationRole.User)]
        [InlineData(OrganizationRole.LocalAdmin)]
        [InlineData(OrganizationRole.GlobalAdmin)]
        public async Task Only_Global_Admin_Can_Add_Any_Local_Admin(OrganizationRole role)
        {
            var org = await CreateOrganizationAsync();
            var user = await CreateUserWithRoleAsync(org.Uuid, OrganizationRoleChoice.User);

            var result = await UsersV2Helper.AddLocalAdmin(org.Uuid, user.Uuid, role);

            var shouldBeAllowed = role == OrganizationRole.GlobalAdmin;
            Assert.Equal(shouldBeAllowed, result.IsSuccessStatusCode);
        }

        [Theory]
        [InlineData(OrganizationRole.User)]
        [InlineData(OrganizationRole.LocalAdmin)]
        [InlineData(OrganizationRole.GlobalAdmin)]
        public async Task Only_Global_Can_Remove_Any_Local_Admin(OrganizationRole role)
        {
            var org = await CreateOrganizationAsync();
            var user = await CreateUserWithRoleAsync(org.Uuid, OrganizationRoleChoice.LocalAdmin);

            var result = await UsersV2Helper.RemoveLocalAdmin(org.Uuid, user.Uuid, role);

            var shouldBeAllowed = role == OrganizationRole.GlobalAdmin;
            Assert.Equal(shouldBeAllowed, result.IsSuccessStatusCode);
        }

        [Fact]
        public async Task Can_Add_User_As_Local_Admin_In_Organization_The_User_Is_Not_In()
        {
            var otherOrg = await CreateOrganizationAsync();
            var (_, user) = await CreateOrgAndUser();

            var result = await UsersV2Helper.AddLocalAdmin(otherOrg.Uuid, user.Uuid);

            Assert.True(result.IsSuccessStatusCode);
        }

        [Theory]
        [InlineData(OrganizationRole.User)]
        [InlineData(OrganizationRole.LocalAdmin)]
        [InlineData(OrganizationRole.GlobalAdmin)]
        public async Task Can_Only_Patch_System_Integrators_As_Global_Admin(OrganizationRole role)
        {
            var (_, user) = await CreateOrgAndUser();

            var result = await UsersV2Helper.UpdateSystemIntegrator(user.Uuid, A<bool>(), role);

            var isGlobalAdmin = role == OrganizationRole.GlobalAdmin;
            Assert.Equal(isGlobalAdmin, result.IsSuccessStatusCode);
        }

        [Fact]
        public async Task Can_Get_System_Integrators()
        {
            var (_, user) = await CreateOrgAndUser();
            await UsersV2Helper.UpdateSystemIntegrator(user.Uuid, true);

            var result = await UsersV2Helper.GetSystemIntegrators();

            Assert.Contains(user.Uuid, result.Select(x => x.Uuid));
        }

        [Fact]
        public async Task Can_Set_Default_Unit()
        {
            var (organization, user) = await CreateOrgAndUser();
            var token = await HttpApi.GetTokenAsync(OrganizationRole.GlobalAdmin);
            var units = await OrganizationUnitV2Helper.GetOrganizationUnitsAsync(token.Token, organization.Uuid);
            var parentUnit = Assert.Single(units);

            var unit = await OrganizationUnitV2Helper.CreateUnitAsync(organization.Uuid, new CreateOrganizationUnitRequestDTO
            {
                Name = A<string>(),
                Origin = A<OrganizationUnitOriginChoice>(),
                ParentUuid = parentUnit.Uuid,
                LocalId = A<string>()
            });

            await UsersV2Helper.SetDefaultUnit(organization.Uuid, user.Uuid, unit.Uuid);

            var defaultUnit = await UsersV2Helper.GetDefaultUnit(organization.Uuid, user.Uuid);

            Assert.Equal(unit.Uuid, defaultUnit.Uuid);
        }

        private async Task<(ShallowOrganizationResponseDTO, UserResponseDTO)> CreateOrgAndUser()
        {
            var org = await CreateOrganizationAsync();
            var user = await CreateUserAsync(org.Uuid);
            return (org, user);
        }

        private void AssertUserEqualsUpdateRequest(UpdateUserRequestDTO request, UserResponseDTO response, Guid unitUuid)
        {
            Assert.Equal(request.Email, response.Email);
            Assert.Equal(request.FirstName, response.FirstName);
            Assert.Equal(request.LastName, response.LastName);
            Assert.Equal(unitUuid, response.DefaultOrganizationUnit?.Uuid);

            AssertBaseUserRequestMatches(request, response);
        }

        private void AssertBaseUserRequestMatches(BaseUserRequestDTO request, UserResponseDTO response)
        {
            Assert.Equal(request.PhoneNumber, response.PhoneNumber);
            Assert.Equal(request.DefaultUserStartPreference, response.DefaultUserStartPreference);
            Assert.Equal(request.HasApiAccess, response.HasApiAccess);
            Assert.Equal(request.HasStakeHolderAccess, response.HasStakeHolderAccess);

            AssertUserRoles(request.Roles, response.Roles);
        }

        private void AssertUserRoles(IEnumerable<OrganizationRoleChoice>? requestRoles, IEnumerable<OrganizationRoleChoice>? responseRoles)
        {
            var requestRolesList = requestRoles?.ToList() ?? new List<OrganizationRoleChoice>();
            var responseRolesList = responseRoles?.ToList() ?? new List<OrganizationRoleChoice>();
            Assert.Equal(requestRolesList.Count, responseRolesList.Count);
            foreach (var requestRole in requestRolesList)
            {
                Assert.Contains(requestRole, responseRolesList);
            }
        }

        private string CreateName()
        {
            return $"{nameof(UserInternalApiV2Test)}{A<string>()}";
        }

        private async Task<UserResponseDTO> CreateUserWithRoleAsync(Guid organizationUuid, OrganizationRoleChoice role)
        {
            var request = CreateCreateUserRequest();
            request.Roles = new List<OrganizationRoleChoice> { role };
            return await UsersV2Helper.CreateUser(organizationUuid, request);
        }

        private CreateUserRequestDTO CreateCreateUserRequest()
        {
            return new CreateUserRequestDTO
            {
                Email = CreateEmail(),
                FirstName = CreateName(),
                LastName = CreateName(),
                PhoneNumber = "11223344",
                DefaultUserStartPreference = A<DefaultUserStartPreferenceChoice>(),
                HasApiAccess = A<bool>(),
                HasStakeHolderAccess = A<bool>(),
                Roles = A<IEnumerable<OrganizationRoleChoice>>(),
                SendMail = A<bool>()
            };
        }
    }
}

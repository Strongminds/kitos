using System;
using System.Collections.Generic;
using System.Linq;
using Core.Abstractions.Types;
using Core.ApplicationServices.Authorization;
using Core.ApplicationServices.Model.Users;
using Core.DomainModel;
using Core.DomainModel.Organization;
using Core.DomainServices;
using Core.DomainServices.Repositories.Organization;

namespace Core.ApplicationServices.Users;

public class UserDeletionReviewService(
    IOrganizationRepository organizations,
    IOrganizationalUserContext actor,
    IUserRepository users) : IUserDeletionReviewService
{
    public Result<UserDeletionReviewResult, OperationError> Review(
        Guid organizationUuid, IReadOnlyCollection<Guid> userUuids)
    {
        if (userUuids.Count == 0 || userUuids.Contains(Guid.Empty))
            return new OperationError("Provide at least one non-empty user UUID.", OperationFailure.BadInput);

        return ExternalUserChangeReadService.GetAuthorizedOrganizationId(organizations, actor, organizationUuid)
            .Select(organizationId => LoadReview(organizationId, userUuids.Distinct().ToArray()));
    }

    private UserDeletionReviewResult LoadReview(int organizationId, Guid[] userUuids)
    {
        var members = users.AsQueryable().Where(user => !user.Deleted && userUuids.Contains(user.Uuid) &&
            user.OrganizationRights.Any(right => right.OrganizationId == organizationId && right.Role == OrganizationRole.User));
        var names = members.Select(user => new { user.Uuid, user.Name, user.LastName })
            .ToDictionary(user => user.Uuid, user => $"{user.Name} {user.LastName}");
        var missing = userUuids.Where(uuid => !names.ContainsKey(uuid)).ToArray();
        if (names.Count == 0)
            return new UserDeletionReviewResult([], missing);

        var unitRights = LoadUnitRights(members, organizationId);
        var systemRights = LoadSystemRights(members, organizationId);
        var contractRights = LoadContractRights(members, organizationId);
        var dataProcessingRights = LoadDataProcessingRights(members, organizationId);
        var reviews = userUuids.Where(names.ContainsKey).Select(uuid => new UserDeletionReview(uuid, names[uuid],
            unitRights[uuid].ToArray(), systemRights[uuid].ToArray(), contractRights[uuid].ToArray(),
            dataProcessingRights[uuid].ToArray())).ToArray();

        return new UserDeletionReviewResult(reviews, missing);
    }

    private static ILookup<Guid, UserDeletionReviewAssignment> LoadUnitRights(IQueryable<User> members, int organizationId) =>
        members.SelectMany(user => user.OrganizationUnitRights.Where(right => right.Object.OrganizationId == organizationId),
                (user, right) => new
                {
                    user.Uuid,
                    Assignment = new UserDeletionReviewAssignment(right.Object.Uuid, right.Object.Name, right.Id,
                        right.RoleId, right.Role.Uuid, right.Role.Name)
                })
            .ToLookup(row => row.Uuid, row => row.Assignment);

    private static ILookup<Guid, UserDeletionReviewAssignment> LoadSystemRights(IQueryable<User> members, int organizationId) =>
        members.SelectMany(user => user.ItSystemRights.Where(right => right.Object.OrganizationId == organizationId),
                (user, right) => new
                {
                    user.Uuid,
                    Assignment = new UserDeletionReviewAssignment(right.Object.Uuid, right.Object.ItSystem.Name, right.Id,
                        right.RoleId, right.Role.Uuid, right.Role.Name)
                })
            .ToLookup(row => row.Uuid, row => row.Assignment);

    private static ILookup<Guid, UserDeletionReviewAssignment> LoadContractRights(IQueryable<User> members, int organizationId) =>
        members.SelectMany(user => user.ItContractRights.Where(right => right.Object.OrganizationId == organizationId),
                (user, right) => new
                {
                    user.Uuid,
                    Assignment = new UserDeletionReviewAssignment(right.Object.Uuid, right.Object.Name, right.Id,
                        right.RoleId, right.Role.Uuid, right.Role.Name)
                })
            .ToLookup(row => row.Uuid, row => row.Assignment);

    private static ILookup<Guid, UserDeletionReviewAssignment> LoadDataProcessingRights(
        IQueryable<User> members, int organizationId) =>
        members.SelectMany(user => user.DataProcessingRegistrationRights.Where(right => right.Object.OrganizationId == organizationId),
                (user, right) => new
                {
                    user.Uuid,
                    Assignment = new UserDeletionReviewAssignment(right.Object.Uuid, right.Object.Name, right.Id,
                        right.RoleId, right.Role.Uuid, right.Role.Name)
                })
            .ToLookup(row => row.Uuid, row => row.Assignment);
}

using System;
using System.Collections.Generic;

namespace Core.ApplicationServices.Model.Users;

public record UserDeletionReviewResult(
    IReadOnlyList<UserDeletionReview> Users,
    IReadOnlyList<Guid> MissingUserUuids);

public record UserDeletionReview(
    Guid UserUuid,
    string DisplayName,
    IReadOnlyList<UserDeletionReviewAssignment> UnitRights,
    IReadOnlyList<UserDeletionReviewAssignment> SystemRights,
    IReadOnlyList<UserDeletionReviewAssignment> ContractRights,
    IReadOnlyList<UserDeletionReviewAssignment> DataProcessingRights);

public record UserDeletionReviewAssignment(
    Guid EntityUuid, string EntityName, int AssignmentId, int RoleId, Guid RoleUuid, string RoleName);

using System;
using System.Collections.Generic;

namespace Presentation.Web.Models.API.V2.Internal.Response.User;

/// <param name="Users">Organization members found, including users with no assignments.</param>
/// <param name="MissingUserUuids">Requested UUIDs that do not identify a current member of the organization.</param>
public record UserDeletionReviewResponseDTO(
    IReadOnlyList<UserDeletionReviewUserResponseDTO> Users,
    IReadOnlyList<Guid> MissingUserUuids);

public record UserDeletionReviewUserResponseDTO(
    Guid UserUuid,
    string DisplayName,
    IReadOnlyList<UserDeletionReviewAssignmentResponseDTO> UnitRights,
    IReadOnlyList<UserDeletionReviewAssignmentResponseDTO> SystemRights,
    IReadOnlyList<UserDeletionReviewAssignmentResponseDTO> ContractRights,
    IReadOnlyList<UserDeletionReviewAssignmentResponseDTO> DataProcessingRights);

/// <param name="EntityUuid">The UUID of the entity on which the role is assigned.</param>
/// <param name="EntityName">The name of the entity on which the role is assigned.</param>
/// <param name="AssignmentId">The assignment identifier to send as roleId in the transfer-roles request.</param>
/// <param name="RoleId">The identifier of the assigned role definition.</param>
/// <param name="RoleUuid">The UUID of the assigned role definition.</param>
/// <param name="RoleName">The name of the assigned role definition.</param>
public record UserDeletionReviewAssignmentResponseDTO(
    Guid EntityUuid, string EntityName, int AssignmentId, int RoleId, Guid RoleUuid, string RoleName);

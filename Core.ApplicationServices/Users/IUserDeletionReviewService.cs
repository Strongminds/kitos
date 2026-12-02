using System;
using System.Collections.Generic;
using Core.Abstractions.Types;
using Core.ApplicationServices.Model.Users;

namespace Core.ApplicationServices.Users;

public interface IUserDeletionReviewService
{
    Result<UserDeletionReviewResult, OperationError> Review(Guid organizationUuid, IReadOnlyCollection<Guid> userUuids);
}

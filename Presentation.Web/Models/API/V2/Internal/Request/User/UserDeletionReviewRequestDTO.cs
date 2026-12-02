using System;
using System.ComponentModel.DataAnnotations;

namespace Presentation.Web.Models.API.V2.Internal.Request.User;

public class UserDeletionReviewRequestDTO
{
    [Required]
    [MinLength(1)]
    public required Guid[] UserUuids { get; set; }
}

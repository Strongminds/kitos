using System.ComponentModel.DataAnnotations;

namespace Presentation.Web.Models.API.V2.Internal.Request.Organizations
{
    public class SystemUsageDeletionRestrictionRequestDTO
    {
        [Required]
        public bool RestrictSystemUsageDeletion { get; set; }
    }
}

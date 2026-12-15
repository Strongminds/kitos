using Newtonsoft.Json;

namespace Presentation.Web.Models.API.V2.Internal.Request.Organizations
{
    public class SystemUsageDeletionRestrictionRequestDTO
    {
        [JsonRequired]
        public bool RestrictSystemUsageDeletion { get; set; }
    }
}

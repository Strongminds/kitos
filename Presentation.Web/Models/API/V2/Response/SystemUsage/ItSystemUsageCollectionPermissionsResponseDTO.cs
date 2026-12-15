using Presentation.Web.Models.API.V2.Response.Shared;

namespace Presentation.Web.Models.API.V2.Response.SystemUsage
{
    public class ItSystemUsageCollectionPermissionsResponseDTO : ResourceCollectionPermissionsResponseDTO
    {
        /// <summary>
        /// True when the API client can delete any IT system usage in the organization.
        /// </summary>
        public bool Delete { get; set; }
    }
}

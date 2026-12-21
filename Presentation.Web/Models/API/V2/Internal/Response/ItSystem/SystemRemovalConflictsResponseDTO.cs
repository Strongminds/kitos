using System.Collections.Generic;
using Presentation.Web.Models.API.V2.Response.Generic.Identity;

namespace Presentation.Web.Models.API.V2.Internal.Response.ItSystem
{
    public sealed record SystemRemovalConflictsResponseDTO(
        List<IdentityNamePairResponseDTO> UsingOrganizations,
        List<IdentityNamePairResponseDTO> ChildSystems,
        List<IdentityNamePairResponseDTO> ExhibitedInterfaces);
}

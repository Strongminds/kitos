using System.Collections.Generic;
using Presentation.Web.Models.API.V2.Response.Generic.Identity;

namespace Presentation.Web.Models.API.V2.Internal.Response.ItSystem;

public sealed record SystemRemovalConflictsResponseDTO(
    IReadOnlyList<IdentityNamePairResponseDTO> UsingOrganizations,
    IReadOnlyList<IdentityNamePairResponseDTO> ChildSystems,
    IReadOnlyList<IdentityNamePairResponseDTO> ExhibitedInterfaces);

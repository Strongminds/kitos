using System.Collections.Generic;
using Core.DomainModel.ItSystem;
using Core.DomainModel.Organization;

namespace Core.ApplicationServices.Model.System;

public sealed record SystemRemovalConflicts(
    IReadOnlyList<Organization> Organizations,
    IReadOnlyList<ItSystem> ChildSystems,
    IReadOnlyList<ItInterface> ExhibitedInterfaces);

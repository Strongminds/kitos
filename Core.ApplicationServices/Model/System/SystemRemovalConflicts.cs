using System.Collections.Generic;
using Core.DomainModel.ItSystem;
using Core.DomainModel.ItSystemUsage;

namespace Core.ApplicationServices.Model.System;

public sealed record SystemRemovalConflicts(
    IReadOnlyList<ItSystemUsage> Usages,
    IReadOnlyList<ItSystem> ChildSystems,
    IReadOnlyList<ItInterface> ExhibitedInterfaces);

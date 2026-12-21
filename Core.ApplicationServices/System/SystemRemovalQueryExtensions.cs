using System;
using System.Collections.Generic;
using System.Linq;
using Core.ApplicationServices.Model.System;
using Core.DomainModel;
using Core.DomainModel.ItSystem;
using Core.DomainModel.Organization;

namespace Core.ApplicationServices.System;

internal static class SystemRemovalQueryExtensions
{
    internal static SystemRemovalConflicts GetRemovalConflicts(this IQueryable<ItSystem> systems, int systemId)
    {
        var system = systems.Where(candidate => candidate.Id == systemId);
        return new SystemRemovalConflicts(
            system.SelectUsingOrganizations().ToListOrderedByName(),
            system.SelectChildSystems().ToListOrderedByName(),
            system.SelectExhibitedInterfaces().ToListOrderedByName());
    }

    private static IQueryable<Organization> SelectUsingOrganizations(this IQueryable<ItSystem> systems) =>
        systems.SelectMany(system => system.Usages).Select(usage => usage.Organization).Distinct();

    private static IQueryable<ItSystem> SelectChildSystems(this IQueryable<ItSystem> systems) =>
        systems.SelectMany(system => system.Children);

    private static IQueryable<ItInterface> SelectExhibitedInterfaces(this IQueryable<ItSystem> systems) =>
        systems.SelectMany(system => system.ItInterfaceExhibits).Select(exhibit => exhibit.ItInterface);

    private static List<T> ToListOrderedByName<T>(this IQueryable<T> entities) where T : IHasName =>
        entities.AsEnumerable().OrderBy(entity => entity.Name, StringComparer.Ordinal).ToList();
}

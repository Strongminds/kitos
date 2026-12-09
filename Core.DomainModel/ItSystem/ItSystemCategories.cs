// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Defines the ItSystemCategories type.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;

namespace Core.DomainModel.ItSystem
{
    using Core.DomainModel.ItSystemUsage;

    public class ItSystemCategories : OptionEntity<ItSystemUsage>
    {
        public virtual ICollection<ItSystemUsageDataClassification> UsageAssignments { get; set; } = new HashSet<ItSystemUsageDataClassification>();
    }
}

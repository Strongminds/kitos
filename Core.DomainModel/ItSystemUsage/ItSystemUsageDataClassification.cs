using Core.DomainModel.ItSystem;

namespace Core.DomainModel.ItSystemUsage
{
    public class ItSystemUsageDataClassification
    {
        protected ItSystemUsageDataClassification()
        {
        }

        internal ItSystemUsageDataClassification(ItSystemUsage usage, ItSystemCategories classification)
        {
            ItSystemUsage = usage;
            ItSystemUsageId = usage.Id;
            ItSystemCategories = classification;
            ItSystemCategoryId = classification.Id;
        }

        public int ItSystemUsageId { get; private set; }
        public virtual ItSystemUsage ItSystemUsage { get; private set; }
        public int ItSystemCategoryId { get; private set; }
        public virtual ItSystemCategories ItSystemCategories { get; private set; }
    }
}

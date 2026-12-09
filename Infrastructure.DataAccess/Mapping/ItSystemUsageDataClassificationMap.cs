using Core.DomainModel.ItSystemUsage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.DataAccess.Mapping
{
    public class ItSystemUsageDataClassificationMap : IEntityTypeConfiguration<ItSystemUsageDataClassification>
    {
        public void Configure(EntityTypeBuilder<ItSystemUsageDataClassification> builder)
        {
            builder.ToTable("ItSystemUsageDataClassifications");
            builder.HasKey(x => new { x.ItSystemCategoryId, x.ItSystemUsageId });

            builder.HasOne(x => x.ItSystemCategories)
                .WithMany(x => x.UsageAssignments)
                .HasForeignKey(x => x.ItSystemCategoryId);

            builder.HasOne(x => x.ItSystemUsage)
                .WithMany(x => x.DataClassifications)
                .HasForeignKey(x => x.ItSystemUsageId);
        }
    }
}

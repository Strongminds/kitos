using Core.DomainModel.ItContract.Read;
using Core.DomainModel.ItSystem;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.DataAccess.Mapping
{
    public class ItContractSupplierOverviewItSystemUsageReadModelMap : IEntityTypeConfiguration<ItContractSupplierOverviewItSystemUsageReadModel>
    {
        public void Configure(EntityTypeBuilder<ItContractSupplierOverviewItSystemUsageReadModel> builder)
        {
            builder.HasKey(x => x.Id);
            builder.HasIndex(x => new { x.ParentId, x.ItSystemUsageId }).IsUnique();
            builder.Property(x => x.ItSystemName).HasMaxLength(ItSystem.MaxNameLength);
        }
    }
}

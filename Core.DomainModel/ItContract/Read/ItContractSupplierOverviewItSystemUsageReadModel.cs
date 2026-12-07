using System;

namespace Core.DomainModel.ItContract.Read
{
    public class ItContractSupplierOverviewItSystemUsageReadModel : IHasId
    {
        public int Id { get; set; }
        public int ItSystemUsageId { get; set; }
        public Guid ItSystemUsageUuid { get; set; }
        public Guid ItSystemUuid { get; set; }
        public string ItSystemName { get; set; }
        public int ParentId { get; set; }
        public virtual ItContractSupplierOverviewReadModel Parent { get; set; }
    }
}

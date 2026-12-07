using System;
using System.Collections.Generic;
using OrganizationEntity = Core.DomainModel.Organization.Organization;

namespace Core.DomainModel.ItContract.Read
{
    public class ItContractSupplierOverviewReadModel : IHasId, IOwnedByOrganization
    {
        public int Id { get; set; }
        public int OrganizationId { get; set; }
        public virtual OrganizationEntity Organization { get; set; }
        public int SupplierId { get; set; }
        public int[] SourceContractIds { get; set; } = Array.Empty<int>();
        public ItContractSupplierType SupplierType { get; set; }
        public Guid SupplierUuid { get; set; }
        public string SupplierName { get; set; }
        public string SupplierCvr { get; set; }
        public string SupplierForeignCvr { get; set; }
        public bool IsSupplierDisabled { get; set; }
        public Guid? HighestCriticalityUuid { get; set; }
        public string HighestCriticalityName { get; set; }
        public int? HighestCriticalityRank { get; set; }
        public string ContractsAtHighestCriticalityCsv { get; set; }
        public virtual ICollection<ItContractSupplierOverviewAtCriticalityContractReadModel> ContractsAtHighestCriticality { get; set; } = new List<ItContractSupplierOverviewAtCriticalityContractReadModel>();
        public Guid? HighestSystemCriticalityUuid { get; set; }
        public string HighestSystemCriticalityName { get; set; }
        public int? HighestSystemCriticalityRank { get; set; }
        public string ItSystemUsagesCsv { get; set; }
        public virtual ICollection<ItContractSupplierOverviewItSystemUsageReadModel> ItSystemUsages { get; set; } = new List<ItContractSupplierOverviewItSystemUsageReadModel>();
    }
}

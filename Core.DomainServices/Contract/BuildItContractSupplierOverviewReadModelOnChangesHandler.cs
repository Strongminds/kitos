using System.Linq;
using Core.DomainModel.BackgroundJobs;
using Core.DomainModel.Events;
using Core.DomainModel.ItContract;
using Core.DomainModel.ItSystem;
using Core.DomainModel.ItSystemUsage;
using Core.DomainModel.Organization;
using Core.DomainServices.Repositories.BackgroundJobs;

namespace Core.DomainServices.Contract
{
    public class BuildItContractSupplierOverviewReadModelOnChangesHandler(
        IPendingReadModelUpdateRepository pendingReadModelUpdateRepository,
        IGenericRepository<ItContract> contractRepository)
        :
            IDomainEventHandler<EntityCreatedEvent<ItContract>>,
            IDomainEventHandler<EntityUpdatedEvent<ItContract>>,
            IDomainEventHandler<EntityBeingDeletedEvent<ItContract>>,
            IDomainEventHandler<EntityUpdatedEvent<CriticalityType>>,
            IDomainEventHandler<EntityUpdatedEvent<ItSystemUsage>>,
            IDomainEventHandler<EntityBeingDeletedEvent<ItSystemUsage>>,
            IDomainEventHandler<EntityUpdatedEvent<ItSystem>>,
            IDomainEventHandler<EntityUpdatedEvent<SystemUsageCriticalityLevel>>,
            IDomainEventHandler<EntityUpdatedEvent<Organization>>,
            IDomainEventHandler<EntityBeingDeletedEvent<Organization>>
    {
        public void Handle(EntityCreatedEvent<ItContract> domainEvent)
        {
            pendingReadModelUpdateRepository.Add(PendingReadModelUpdate.Create(domainEvent.Entity.Id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview));
        }

        public void Handle(EntityUpdatedEvent<ItContract> domainEvent)
        {
            pendingReadModelUpdateRepository.Add(PendingReadModelUpdate.Create(domainEvent.Entity.Id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview));
        }

        public void Handle(EntityBeingDeletedEvent<ItContract> domainEvent)
        {
            pendingReadModelUpdateRepository.Add(PendingReadModelUpdate.Create(domainEvent.Entity.Id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview));
        }

        public void Handle(EntityUpdatedEvent<CriticalityType> domainEvent)
        {
            pendingReadModelUpdateRepository.Add(PendingReadModelUpdate.Create(domainEvent.Entity.Id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview_CriticalityType));
        }

        public void Handle(EntityUpdatedEvent<ItSystemUsage> domainEvent)
        {
            ScheduleContractsForSystemUsage(domainEvent.Entity.Id);
        }

        public void Handle(EntityBeingDeletedEvent<ItSystemUsage> domainEvent)
        {
            ScheduleContractsForSystemUsage(domainEvent.Entity.Id);
        }

        public void Handle(EntityUpdatedEvent<ItSystem> domainEvent)
        {
            var systemId = domainEvent.Entity.Id;
            ScheduleContracts(GetSupplierContractSystemUsages().Where(link => link.ItSystemUsage.ItSystemId == systemId));
        }

        public void Handle(EntityUpdatedEvent<SystemUsageCriticalityLevel> domainEvent)
        {
            var criticalityId = domainEvent.Entity.Id;
            ScheduleContracts(GetSupplierContractSystemUsages().Where(link => link.ItSystemUsage.SystemUsageCriticalityLevelId == criticalityId));
        }

        public void Handle(EntityUpdatedEvent<Organization> domainEvent)
        {
            pendingReadModelUpdateRepository.Add(PendingReadModelUpdate.Create(domainEvent.Entity.Id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview_Organization));
        }

        public void Handle(EntityBeingDeletedEvent<Organization> domainEvent)
        {
            pendingReadModelUpdateRepository.Add(PendingReadModelUpdate.Create(domainEvent.Entity.Id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview_Organization));
        }

        private IQueryable<ItContractItSystemUsage> GetSupplierContractSystemUsages()
        {
            return contractRepository.AsQueryable().Where(contract => contract.SupplierId.HasValue)
                .SelectMany(contract => contract.AssociatedSystemUsages);
        }

        private void ScheduleContractsForSystemUsage(int usageId)
        {
            ScheduleContracts(GetSupplierContractSystemUsages().Where(link => link.ItSystemUsageId == usageId));
        }

        private void ScheduleContracts(IQueryable<ItContractItSystemUsage> links)
        {
            var contractIds = links.Select(link => link.ItContractId).Distinct().ToList();
            if (contractIds.Count > 0)
            {
                pendingReadModelUpdateRepository.AddMany(contractIds.Select(id =>
                    PendingReadModelUpdate.Create(id, PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview)));
            }
        }
    }
}

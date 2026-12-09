using System.Linq;
using Core.DomainModel.ItContract.Read;
using Core.DomainServices;
using Core.DomainServices.Repositories.Contract;
using Moq;
using Tests.Toolkit.Patterns;
using Xunit;

namespace Tests.Unit.Core.DomainServices.Repositories
{
    public class ItContractSupplierOverviewReadModelRepositoryTest : WithAutoFixture
    {
        [Fact]
        public void GetByContractId_MatchesOnlySourceContractIds()
        {
            var contractId = A<int>();
            var sourceMatch = new ItContractSupplierOverviewReadModel { SourceContractIds = new[] { contractId } };
            var criticalityMatch = new ItContractSupplierOverviewReadModel();
            criticalityMatch.ContractsAtHighestCriticality.Add(
                new ItContractSupplierOverviewAtCriticalityContractReadModel { ContractId = contractId });
            var repository = new Mock<IGenericRepository<ItContractSupplierOverviewReadModel>>();
            repository.Setup(x => x.AsQueryable()).Returns(new[] { sourceMatch, criticalityMatch }.AsQueryable());
            var sut = new ItContractSupplierOverviewReadModelRepository(repository.Object);

            Assert.Same(sourceMatch, Assert.Single(sut.GetByContractId(contractId)));
        }
    }
}

using System;
using System.Linq;
using Core.DomainModel.GDPR;
using Core.DomainModel.GDPR.Read;
using Core.DomainModel.Shared;
using Core.DomainServices;
using Core.DomainServices.Repositories.GDPR;
using Moq;
using Xunit;

namespace Tests.Unit.Core.ApplicationServices.DomainServices.GDPR
{
    public class DataProcessingRegistrationReadModelRepositoryTest
    {
        [Theory]
        [InlineData(0, YesNoUndecidedOption.No, true)]
        [InlineData(1, YesNoUndecidedOption.No, false)]
        [InlineData(1, YesNoUndecidedOption.Yes, true)]
        [InlineData(-1, YesNoUndecidedOption.Yes, false)]
        [InlineData(null, YesNoUndecidedOption.No, false)]
        [InlineData(null, null, true)]
        public void GetReadModelsWithStaleDateDependentFields_Finds_Stale_Oversight_Status(
            int? daysFromToday, YesNoUndecidedOption? storedStatus, bool expectedStale)
        {
            var readModel = new DataProcessingRegistrationReadModel
            {
                SourceEntity = new DataProcessingRegistration(),
                ActiveAccordingToMainContract = true,
                LatestOversightDate = daysFromToday.HasValue ? DateTime.Today.AddDays(daysFromToday.Value).AddHours(12) : null,
                IsOversightCompleted = storedStatus
            };
            var repository = new Mock<IGenericRepository<DataProcessingRegistrationReadModel>>();
            repository.Setup(x => x.AsQueryable()).Returns(new[] { readModel }.AsQueryable());
            var sut = new DataProcessingRegistrationReadModelRepository(repository.Object);

            var staleReadModels = sut.GetReadModelsWithStaleDateDependentFields();

            Assert.Equal(expectedStale, staleReadModels.Any());
        }
    }
}

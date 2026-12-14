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
        [InlineData(YesNoUndecidedOption.No, true, 1, 0)]
        [InlineData(YesNoUndecidedOption.No, true, 1, -1)]
        [InlineData(YesNoUndecidedOption.No, false, 1)]
        [InlineData(YesNoUndecidedOption.Yes, true, 1)]
        [InlineData(YesNoUndecidedOption.Yes, false, -1)]
        [InlineData(YesNoUndecidedOption.No, false)]
        [InlineData(null, true)]
        public void GetReadModelsWithStaleDateDependentFields_Finds_Stale_Oversight_Status(
            YesNoUndecidedOption? storedStatus, bool expectedStale, params int[] oversightDaysFromToday)
        {
            var today = DateTime.Today;
            var registration = new DataProcessingRegistration();
            foreach (var daysFromToday in oversightDaysFromToday)
            {
                registration.AssignOversightDate(today.AddDays(daysFromToday).AddHours(12), string.Empty, null, null, null);
            }

            var readModel = new DataProcessingRegistrationReadModel
            {
                SourceEntity = registration,
                ActiveAccordingToMainContract = true,
                LatestOversightDate = registration.GetLatestOversight().Select(x => (DateTime?)x.OversightDate).GetValueOrDefault(),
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

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AutoFixture;
using AutoFixture.AutoMoq;
using Core.ApplicationServices;
using Core.ApplicationServices.ScheduledJobs;
using Core.BackgroundJobs.Model.Maintenance;
using Core.DomainModel.Advice;
using Core.DomainServices;
using Core.DomainServices.Time;
using Hangfire.Common;
using Hangfire.Storage;
using Hangfire.Storage.Monitoring;
using Infrastructure.DataAccess;
using Infrastructure.DataAccess.Services;
using Infrastructure.Services.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using Npgsql;
using Tests.Integration.Presentation.Web.Tools;
using Tests.Integration.Presentation.Web.Tools.XUnit;
using Xunit;

namespace Tests.Integration.Presentation.Web.Notifications
{
    [Collection(nameof(SequentialTestGroup))]
    public class DeactivateExpiredAdvicesTest
    {
        [Fact]
        public async Task Execute_OnlyDeactivatesActiveScheduledNotificationsPastTheirEndDate()
        {
            await using var db = TestEnvironment.GetDatabase();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
            var ownerId = await db.Users.Select(user => user.Id).FirstAsync();
            var today = new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc);
            var yesterday = today.AddDays(-1);
            var expired = CreateAdvice(ownerId, yesterday);
            var endingToday = CreateAdvice(ownerId, today);
            var endingLater = CreateAdvice(ownerId, today.AddDays(1));
            var noEndDate = CreateAdvice(ownerId, null);
            var inactive = CreateAdvice(ownerId, yesterday);
            inactive.IsActive = false;
            var immediate = CreateAdvice(ownerId, yesterday);
            immediate.AdviceType = AdviceType.Immediate;

            var advices = new[] { expired, endingToday, endingLater, noEndDate, inactive, immediate };
            db.Advices.AddRange(advices);
            await db.SaveChangesAsync();

            var ids = advices.Select(advice => advice.Id).ToArray();
            var hangfireApi = CreateHangfireApi(expired, endingToday);
            var repository = CreateScopedAdviceRepository(db, ids);
            var job = new DeactivateExpiredAdvices(CreateAdviceService(db, today, hangfireApi.Object, repository));
            Assert.True(job.Execute().Ok);
            hangfireApi.Verify(x => x.RemoveRecurringJobIfExists(Advice.CreateJobId(expired.Id)), Times.Once);
            hangfireApi.Verify(x => x.RemoveRecurringJobIfExists(Advice.CreateJobId(endingToday.Id)), Times.Never);

            var activeById = await db.Advices
                .Where(advice => ids.Contains(advice.Id))
                .Select(advice => new { advice.Id, advice.IsActive })
                .ToDictionaryAsync(advice => advice.Id, advice => advice.IsActive);

            Assert.False(activeById[expired.Id]);
            Assert.False(activeById[inactive.Id]);
            Assert.True(activeById[endingToday.Id]);
            Assert.True(activeById[endingLater.Id]);
            Assert.True(activeById[noEndDate.Id]);
            Assert.True(activeById[immediate.Id]);
        }

        [Fact]
        public void DeactivateExpired_WhenStopDateChangesAfterRead_FailsWithSerializationErrorAndRetriesWithNewDates()
        {
            using var db = TestEnvironment.GetDatabase();
            var today = new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc);
            var (extended, stillExpired) = InsertExpiredAdvices(db, today);
            var adviceIds = new[] { extended.Id, stillExpired.Id };

            try
            {
                var hangfireApi = CreateHangfireApi(extended, stillExpired);
                var newStopDate = today.AddDays(1);
                var failure = Record.Exception(() =>
                    DeactivateTestAdvices(today, adviceIds, hangfireApi.Object,
                        () => ExtendStopDate(extended.Id, newStopDate)));

                var postgresError = Assert.IsType<PostgresException>(failure?.GetBaseException());
                Assert.Equal(PostgresErrorCodes.SerializationFailure, postgresError.SqlState);
                AssertPersistedAdvice(db, extended.Id, newStopDate, isActive: true);
                AssertPersistedAdvice(db, stillExpired.Id, stillExpired.StopDate, isActive: true);
                hangfireApi.Verify(x => x.RemoveRecurringJobIfExists(It.IsAny<string>()), Times.Never);

                Assert.Equal(1, DeactivateTestAdvices(today, adviceIds, hangfireApi.Object));

                AssertPersistedAdvice(db, extended.Id, newStopDate, isActive: true);
                AssertPersistedAdvice(db, stillExpired.Id, stillExpired.StopDate, isActive: false);
                hangfireApi.Verify(x => x.RemoveRecurringJobIfExists(Advice.CreateJobId(extended.Id)), Times.Never);
                hangfireApi.Verify(x => x.RemoveRecurringJobIfExists(Advice.CreateJobId(stillExpired.Id)), Times.Once);
            }
            finally
            {
                db.Advices.Where(advice => adviceIds.Contains(advice.Id)).ExecuteDelete();
            }
        }

        private static (Advice Extended, Advice StillExpired) InsertExpiredAdvices(KitosContext db, DateTime today)
        {
            var ownerId = db.Users.Select(user => user.Id).First();
            var expiredStopDate = today.AddDays(-1);
            var extended = CreateAdvice(ownerId, expiredStopDate);
            var stillExpired = CreateAdvice(ownerId, expiredStopDate);
            db.Advices.AddRange(extended, stillExpired);
            db.SaveChanges();
            return (extended, stillExpired);
        }

        private static void ExtendStopDate(int adviceId, DateTime newStopDate)
        {
            using var db = TestEnvironment.GetDatabase();
            var advice = db.Advices.Single(advice => advice.Id == adviceId);
            advice.StopDate = newStopDate;
            db.SaveChanges();
        }

        private static int DeactivateTestAdvices(DateTime today, int[] adviceIds, IHangfireApi hangfireApi,
            Action? beforeSave = null)
        {
            using var db = TestEnvironment.GetDatabase();
            var repository = CreateScopedAdviceRepository(db, adviceIds, beforeSave);
            return CreateAdviceService(db, today, hangfireApi, repository).DeactivateExpired();
        }

        private static IGenericRepository<Advice> CreateScopedAdviceRepository(KitosContext db, int[] adviceIds,
            Action? beforeSave = null)
        {
            var repository = new GenericRepository<Advice>(db);
            var scopedRepository = new Mock<IGenericRepository<Advice>>(MockBehavior.Strict);
            scopedRepository.Setup(x => x.AsQueryable())
                .Returns(() => repository.AsQueryable().Where(advice => adviceIds.Contains(advice.Id)));
            scopedRepository.Setup(x => x.Save()).Callback(() =>
            {
                Assert.Equal(IsolationLevel.RepeatableRead,
                    db.Database.CurrentTransaction?.GetDbTransaction().IsolationLevel);
                // Commit the concurrent change after the service's read and before its write.
                beforeSave?.Invoke();
                repository.Save();
            });
            return scopedRepository.Object;
        }

        private static void AssertPersistedAdvice(KitosContext db, int adviceId, DateTime? stopDate, bool isActive)
        {
            var advice = db.Advices.AsNoTracking().Single(advice => advice.Id == adviceId);
            Assert.Equal(stopDate, advice.StopDate);
            Assert.Equal(isActive, advice.IsActive);
        }

        private static IAdviceService CreateAdviceService(KitosContext db, DateTime today, IHangfireApi hangfireApi,
            IGenericRepository<Advice> repository)
        {
            var fixture = new Fixture().Customize(new AutoMoqCustomization());
            fixture.Inject(repository);
            fixture.Inject<IOperationClock>(new FixedOperationClock(today));
            fixture.Inject<ITransactionManager>(new TransactionManager(db));
            fixture.Inject(hangfireApi);
            return fixture.Create<AdviceService>();
        }

        private static Mock<IHangfireApi> CreateHangfireApi(params Advice[] advices)
        {
            var hangfireApi = new Mock<IHangfireApi>();
            hangfireApi.Setup(x => x.GetScheduledJobs(0, int.MaxValue))
                .Returns(new JobList<ScheduledJobDto>(Array.Empty<KeyValuePair<string, ScheduledJobDto>>()));
            hangfireApi.Setup(x => x.GetRecurringJobs()).Returns(advices.Select(advice => new RecurringJobDto
            {
                Id = Advice.CreateJobId(advice.Id),
                Job = Job.FromExpression((IAdviceService service) => service.SendAdvice(advice.Id))
            }).ToList());
            return hangfireApi;
        }

        private static Advice CreateAdvice(int ownerId, DateTime? stopDate)
        {
            return new Advice
            {
                AdviceType = AdviceType.Repeat,
                Scheduling = Scheduling.Day,
                IsActive = true,
                StopDate = stopDate,
                ObjectOwnerId = ownerId,
                LastChangedByUserId = ownerId
            };
        }

        private sealed class FixedOperationClock(DateTime now) : IOperationClock
        {
            public DateTime Now => now;
        }
    }
}

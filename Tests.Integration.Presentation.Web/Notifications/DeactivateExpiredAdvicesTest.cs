using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using AutoFixture;
using AutoFixture.AutoMoq;
using Core.ApplicationServices;
using Core.BackgroundJobs.Model.Maintenance;
using Core.DomainModel.Advice;
using Core.DomainServices;
using Core.DomainServices.Time;
using Infrastructure.DataAccess;
using Infrastructure.DataAccess.Services;
using Infrastructure.Services.DataAccess;
using Microsoft.EntityFrameworkCore;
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

            var job = new DeactivateExpiredAdvices(CreateAdviceService(db, today));
            Assert.True(job.Execute().Ok);

            var ids = advices.Select(advice => advice.Id).ToArray();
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

        private static IAdviceService CreateAdviceService(KitosContext db, DateTime today)
        {
            var fixture = new Fixture().Customize(new AutoMoqCustomization());
            fixture.Inject<IGenericRepository<Advice>>(new GenericRepository<Advice>(db));
            fixture.Inject<IOperationClock>(new FixedOperationClock(today));
            fixture.Inject<ITransactionManager>(new TransactionManager(db));
            return fixture.Create<AdviceService>();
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

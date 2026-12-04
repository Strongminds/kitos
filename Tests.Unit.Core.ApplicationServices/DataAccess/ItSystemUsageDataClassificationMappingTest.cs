using System.Linq;
using Core.DomainModel.ItSystem;
using Core.DomainModel.ItSystemUsage;
using Infrastructure.DataAccess;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Tests.Unit.Core.DataAccess
{
    public class ItSystemUsageDataClassificationMappingTest
    {
        [Fact]
        public void Replacing_Classification_Updates_Join_Rows()
        {
            var options = new DbContextOptionsBuilder<KitosContext>()
                .UseNpgsql("Host=localhost;Database=kitos;Username=postgres")
                .UseLazyLoadingProxies()
                .Options;
            using var context = new KitosContext(options);
            var usage = new ItSystemUsage { Id = 1 };
            var originalClassification = new ItSystemCategories { Id = 1 };
            var replacementClassification = new ItSystemCategories { Id = 2 };
            usage.UpdateDataClassifications([originalClassification]);

            context.Attach(usage);
            context.Attach(replacementClassification);

            usage.UpdateDataClassifications([replacementClassification]);

            var assignments = context.ChangeTracker.Entries<ItSystemUsageDataClassification>()
                .ToDictionary(x => x.Entity.ItSystemCategoryId, x => x.State);
            Assert.Equal(2, assignments.Count);
            Assert.Equal(EntityState.Deleted, assignments[originalClassification.Id]);
            Assert.Equal(EntityState.Added, assignments[replacementClassification.Id]);
            Assert.Equal(EntityState.Unchanged, context.Entry(originalClassification).State);
            Assert.Equal(EntityState.Unchanged, context.Entry(replacementClassification).State);
        }
    }
}

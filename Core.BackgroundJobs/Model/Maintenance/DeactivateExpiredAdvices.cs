using Core.Abstractions.Types;
using Core.ApplicationServices;

namespace Core.BackgroundJobs.Model.Maintenance
{
    public class DeactivateExpiredAdvices
    {
        private readonly IAdviceService _adviceService;

        public DeactivateExpiredAdvices(IAdviceService adviceService)
        {
            _adviceService = adviceService;
        }

        public string Id => StandardJobIds.DeactivateExpiredAdvices;

        public Result<string, OperationError> Execute()
        {
            var deactivatedCount = _adviceService.DeactivateExpired();
            return Result<string, OperationError>.Success($"Deactivated {deactivatedCount} expired advices");
        }
    }
}

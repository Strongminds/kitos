using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Presentation.Web.Controllers.API.V2.Internal.Users;
using Presentation.Web.Infrastructure.Configuration;
using Presentation.Web.Models.API.V2.Internal.Request.User;
using Presentation.Web.Models.API.V2.Internal.Response.User;
using Swashbuckle.AspNetCore.Swagger;
using Xunit;

namespace Tests.Unit.Presentation.Web.Controllers.API.V2;

public class UserDeletionReviewOpenApiTest
{
    [Fact]
    public async Task Internal_V2_OpenApi_Describes_Deletion_Review()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddControllers().AddApplicationPart(typeof(UsersInternalV2Controller).Assembly);
        builder.Services.AddKitosSwagger(isDevelopment: true);
        await using var application = builder.Build();

        var document = application.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v2");
        var path = document.Paths["/api/v2/internal/organization/{organizationUuid}/users/deletion-review"];
        var operation = path.Operations![HttpMethod.Post];

        Assert.NotNull(operation.RequestBody);
        Assert.Contains("200", operation.Responses!);
        Assert.Contains(nameof(UserDeletionReviewRequestDTO), document.Components!.Schemas!);
        Assert.Contains(nameof(UserDeletionReviewResponseDTO), document.Components.Schemas!);
    }
}

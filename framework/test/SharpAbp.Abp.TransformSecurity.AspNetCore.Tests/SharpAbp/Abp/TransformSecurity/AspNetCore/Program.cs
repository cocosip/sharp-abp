using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using SharpAbp.Abp.TransformSecurity.AspNetCore;
using Volo.Abp.AspNetCore.TestBase;

if (args.Any(arg => arg == "--server" || arg == "--internal-msbuild-node"))
{
    return await global::Xunit.MicrosoftTestingPlatform.TestPlatformTestFramework.RunAsync(
        args, global::SelfRegisteredExtensions.AddSelfRegisteredExtensions);
}
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    EnvironmentName = Environments.Staging
});

await builder.RunAbpModuleAsync<AbpTransformSecurityAspNetCoreTestModule>();
return 0;

public partial class Program
{

}

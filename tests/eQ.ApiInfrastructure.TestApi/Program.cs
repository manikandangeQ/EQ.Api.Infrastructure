using eQ.ApiInfrastructure.AspNetCore;
using eQ.ApiInfrastructure.Idempotency;
using eQ.ApiInfrastructure.Validation;

namespace eQ.ApiInfrastructure.TestApi;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllers();
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSingleton<ExecutionCounter>();
        builder.Services
            .AddApiInfrastructure()
            .AddValidatorsFromAssemblyContaining<Program>()
            .AddApiInfrastructureIdempotency();

        var app = builder.Build();
        app.UseApiInfrastructureIdempotency();
        app.MapControllers();
        app.Run();
    }
}

public sealed class ExecutionCounter
{
    private int _value;
    public int Increment() => Interlocked.Increment(ref _value);
}


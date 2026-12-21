using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQ.ApiInfrastructure.Validation.Tests;

public sealed class ValidationAdapterTests
{
    [Fact]
    public async Task Adapter_returns_field_errors()
    {
        var services = new ServiceCollection().AddSingleton<IValidator<Request>>(new RequestValidator()).BuildServiceProvider();
        var adapter = new ModelValidatorAdapter<Request>(services.GetServices<IValidator<Request>>());
        var errors = await adapter.ValidateAsync(new Request(""), default);
        errors.Should().ContainSingle().Which.Field.Should().Be(nameof(Request.Name));
    }

    public sealed record Request(string Name);
    private sealed class RequestValidator : AbstractValidator<Request>
    {
        public RequestValidator() => RuleFor(request => request.Name).NotEmpty();
    }
}


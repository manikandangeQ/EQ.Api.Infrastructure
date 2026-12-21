using eQ.ApiInfrastructure.AspNetCore;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace eQ.ApiInfrastructure.TestApi;

public sealed record TestRequest(string Name);

public sealed class TestRequestValidator : AbstractValidator<TestRequest>
{
    public TestRequestValidator() => RuleFor(request => request.Name).NotEmpty();
}

[ApiController]
[Route("test")]
public sealed class TestController(ExecutionCounter counter) : ControllerBase
{
    [HttpPost("validation")]
    public IActionResult ValidateRequest(TestRequest request) => ApiResponse<TestRequest>.Ok(request).ToActionResult();

    [HttpPost("idempotency")]
    public IActionResult Execute(TestRequest request)
    {
        Response.Headers["X-Execution"] = "captured";
        return ApiResponse<int>.Created(counter.Increment()).ToActionResult();
    }
}

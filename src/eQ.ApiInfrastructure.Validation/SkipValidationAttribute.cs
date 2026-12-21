namespace eQ.ApiInfrastructure.Validation;

/// <summary>Prevents automatic FluentValidation execution for an endpoint.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class SkipValidationAttribute : Attribute;


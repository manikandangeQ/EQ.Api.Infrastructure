using System.Reflection;
using eQ.ApiInfrastructure.AspNetCore;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace eQ.ApiInfrastructure.Validation;

/// <summary>Registers automatic validation infrastructure.</summary>
public static class ValidationBuilderExtensions
{
    /// <summary>Adds validators discovered in an assembly and enables the validation filter.</summary>
    public static ApiInfrastructureBuilder AddValidatorsFromAssembly(
        this ApiInfrastructureBuilder builder,
        Assembly assembly,
        Action<ValidationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(assembly);

        builder.Services.AddValidatorsFromAssembly(assembly);
        if (configure is not null) builder.Services.Configure(configure);
        else builder.Services.AddOptions<ValidationOptions>();

        var modelTypes = assembly.DefinedTypes
            .Where(type => !type.IsAbstract && !type.IsInterface)
            .SelectMany(type => type.ImplementedInterfaces)
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IValidator<>))
            .Select(type => type.GenericTypeArguments[0])
            .Distinct();

        foreach (var modelType in modelTypes)
        {
            var adapterType = typeof(ModelValidatorAdapter<>).MakeGenericType(modelType);
            builder.Services.TryAddEnumerable(ServiceDescriptor.Transient(typeof(IModelValidatorAdapter), adapterType));
        }

        builder.Services.TryAddScoped<ValidationFilter>();
        builder.Services.Configure<MvcOptions>(options => options.Filters.AddService<ValidationFilter>());
        builder.Services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
        return builder;
    }

    /// <summary>Adds validators from the assembly containing <typeparamref name="TMarker"/>.</summary>
    public static ApiInfrastructureBuilder AddValidatorsFromAssemblyContaining<TMarker>(
        this ApiInfrastructureBuilder builder,
        Action<ValidationOptions>? configure = null) =>
        builder.AddValidatorsFromAssembly(typeof(TMarker).Assembly, configure);
}

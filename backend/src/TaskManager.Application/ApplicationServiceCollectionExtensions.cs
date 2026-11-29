using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application.Behaviors;

namespace TaskManager.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = typeof(ApplicationServiceCollectionExtensions).Assembly;

        services.AddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddMediatR(mediatR =>
        {
            mediatR.RegisterServicesFromAssembly(applicationAssembly);
            mediatR.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        return services;
    }
}

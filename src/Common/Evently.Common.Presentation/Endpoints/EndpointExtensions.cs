using System.Reflection;
using Evently.Common.Application.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Evently.Common.Presentation.Endpoints;

public static class EndpointExtensions
{
    /// <summary>
    /// Registers the endpoints of <paramref name="assembly"/> that belong on this host: staff endpoints
    /// (<see cref="IConsoleEndpoint"/>) only on the Console host, everything else only on the public hosts.
    /// </summary>
    public static void AddEndpointsFromAssembly(
        this IServiceCollection services,
        Assembly assembly,
        HostSurface surface = HostSurface.Marketplace)
    {
        ServiceDescriptor[] serviceDescriptors = assembly
            .GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } &&
                           type.IsAssignableTo(typeof(IEndpoint)) &&
                           type.IsAssignableTo(typeof(IConsoleEndpoint)) == (surface == HostSurface.Console))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))
            .ToArray();

        services.TryAddEnumerable(serviceDescriptors);
    }

    public static void MapEndpoints(this WebApplication app, RouteGroupBuilder? routeGroupBuilder = null)
    {
        IEnumerable<IEndpoint> endpoints = app.Services.GetRequiredService<IEnumerable<IEndpoint>>();
        IEndpointRouteBuilder endpointRouteBuilder = routeGroupBuilder is null ? app : routeGroupBuilder;

        foreach (IEndpoint endpoint in endpoints)
        {
            endpoint.MapEndpoint(endpointRouteBuilder);
        }
    }
}

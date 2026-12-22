namespace Evently.Common.Presentation.Endpoints;

/// <summary>
/// An endpoint for Evently staff. Only the Console host maps it; on every public host the route does not exist.
/// Its route starts with <c>console/</c> and it requires <c>AppPolicies.PlatformAdmin</c> (tests on every host check both).
/// </summary>
public interface IConsoleEndpoint : IEndpoint;

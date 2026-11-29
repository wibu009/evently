using System.Reflection;

namespace Evently.Common.Domain.Organizations;

/// <summary>Shared pieces of tenant isolation used by every module's organization access behavior.</summary>
public static class OrganizationAccess
{
    /// <summary>
    /// Unknown, foreign and forbidden targets all answer the same "not found", so ids of other
    /// organizations cannot be probed.
    /// </summary>
    public static readonly Error Denied = Error.NotFound("Organizations.NotFound", "Not found");

    public static bool Grants(OrganizationRole? role, Guid actorId, OrganizationCapability capability) =>
        actorId != Guid.Empty && role is { } r && r.Allows(capability);

    /// <summary>Builds a failed <typeparamref name="TResponse"/> (<see cref="Result"/> or <c>Result&lt;T&gt;</c>).</summary>
    public static TResponse Failure<TResponse>(Error error)
        where TResponse : Result
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)Result.Failure(error);
        }

        Type valueType = typeof(TResponse).GetGenericArguments()[0];
        MethodInfo failure = typeof(Result)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethodDefinition)
            .MakeGenericMethod(valueType);

        return (TResponse)failure.Invoke(null, [error])!;
    }
}

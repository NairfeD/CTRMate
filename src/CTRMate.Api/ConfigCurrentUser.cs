using CTRMate.Application.Abstractions;

namespace CTRMate.Api;

/// <summary>v1 has no login: the user name comes from <c>Demo:UserName</c> (default <c>demo-user</c>).</summary>
internal sealed class ConfigCurrentUser(IConfiguration configuration) : ICurrentUser
{
    public string UserName { get; } = string.IsNullOrWhiteSpace(configuration["Demo:UserName"])
        ? "demo-user"
        : configuration["Demo:UserName"]!;
}

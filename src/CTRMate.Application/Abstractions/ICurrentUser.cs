namespace CTRMate.Application.Abstractions;

/// <summary>The user making the request. v1 has no login, so this comes from configuration.</summary>
public interface ICurrentUser
{
    string UserName { get; }
}

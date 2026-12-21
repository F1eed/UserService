using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Contracts.Users.Operations;

public static class DeleteUser
{
    public readonly record struct Request(IUserIdRequest Target);
}
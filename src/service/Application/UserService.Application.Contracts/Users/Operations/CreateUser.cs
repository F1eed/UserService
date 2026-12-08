using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Contracts.Users.Operations;

public static class CreateUser
{
    public readonly record struct Request(ICreateUserRequest User);

    public abstract record Result
    {
        private Result() { }

        public sealed record Success(IUser User) : Result;
    }
}
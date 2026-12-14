using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Contracts.Users.Operations;

public static class UpdateUser
{
    public readonly record struct Request(IUpdateUserRequest Changes);

    public abstract record Result
    {
        private Result() { }

        public sealed record Success(string SuccessMessage) : Result;

        public sealed record NotFound : Result;
    }
}
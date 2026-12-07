using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Contracts.Users.Operations;

public static class GetUser
{
    public record Request(IUserIdRequest Target);

    public abstract record Result
    {
        private Result() { }

        public sealed record Success(IUserData User) : Result;

        public sealed record Failure(string ErrorMessage) : Result;
    }
}
using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Contracts.Users.Operations;

public static class GetUsers
{
    public record Request(IGetUsersRequest Criteria);

    public abstract record Result
    {
        private Result() { }

        public sealed record Success(IReadOnlyCollection<IUserData> Users) : Result;

        public sealed record Failure(string ErrorMessage) : Result;
    }
}
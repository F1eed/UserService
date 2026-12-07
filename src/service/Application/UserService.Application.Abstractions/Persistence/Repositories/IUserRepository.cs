using Itmo.HighLoad.Application.Abstractions.Persistence.Queries;
using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Abstractions.Persistence.Repositories;

public interface IUserRepository
{
    Task<IUserData> AddUserAsync(
        IUser user,
        CancellationToken cancellationToken);

    Task<IUserData?> QueryByIdAsync(
        long userId,
        CancellationToken cancellationToken);

    IAsyncEnumerable<IUserData> QueryByNameAndSurnameAsync(
        UserQueryByNameAndSurname query,
        CancellationToken cancellationToken);

    Task<IUserData?> UpdateUserAsync(
        UserUpdateQuery query,
        CancellationToken cancellationToken);

    Task DeleteUserAsync(
        long userId,
        CancellationToken cancellationToken);
}
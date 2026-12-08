using Itmo.HighLoad.Application.Abstractions.Persistence.Queries;
using Itmo.HighLoad.Application.Model.Users;

namespace Itmo.HighLoad.Application.Abstractions.Persistence.Repositories;

public interface IUserRepository
{
    Task<IUser> AddUserAsync(
        ICreateUserRequest user,
        CancellationToken cancellationToken);

    Task<IUser?> QueryByIdAsync(
        long userId,
        CancellationToken cancellationToken);

    IAsyncEnumerable<IUser> QueryByNameAndSurnameAsync(
        UserQueryByNameAndSurname query,
        CancellationToken cancellationToken);

    Task<IUser?> UpdateUserAsync(
        UserUpdateQuery query,
        CancellationToken cancellationToken);

    Task DeleteUserAsync(
        long userId,
        CancellationToken cancellationToken);
}
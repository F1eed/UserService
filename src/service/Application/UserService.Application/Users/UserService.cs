using Itmo.HighLoad.Application.Abstractions.Persistence.Queries;
using Itmo.HighLoad.Application.Abstractions.Persistence.Repositories;
using Itmo.HighLoad.Application.Contracts.Users;
using Itmo.HighLoad.Application.Contracts.Users.Operations;
using Itmo.HighLoad.Application.Model.Users;
using Microsoft.Extensions.Caching.Memory;

namespace Itmo.HighLoad.Application.Users;

internal sealed class UserService(IUserRepository userRepository, IMemoryCache memoryCache) : IUserService
{
    public async Task<CreateUser.Result> CreateUserAsync(
        CreateUser.Request createUserRequest,
        CancellationToken cancellationToken)
    {
        IUser user = await userRepository
            .AddUserAsync(createUserRequest.User, cancellationToken);

        CacheUser(user);
        return new CreateUser.Result.Success(user);
    }

    public async Task<GetUser.Result> GetUserAsync(
        GetUser.Request getUserRequest,
        CancellationToken cancellationToken)
    {
        IUser? user = await FindUserByIdAsync(getUserRequest.Target.Id, cancellationToken);
        return user is null
            ? new GetUser.Result.Failure("User not found")
            : new GetUser.Result.Success(user);
    }

    public async Task<GetUsers.Result> GetUsersAsync(
        GetUsers.Request getUsersRequest,
        CancellationToken cancellationToken)
    {
        IGetUsersRequest criteria = getUsersRequest.Criteria;
        var query = new UserQueryByNameAndSurname(criteria.Name, criteria.Surname);

        if (memoryCache.TryGetValue(query, out List<IUser>? users) is false || users is null)
        {
            users = await userRepository
                .QueryByNameAndSurnameAsync(query, cancellationToken)
                .ToListAsync(cancellationToken);
            memoryCache.Set(query, users);
        }

        return users.Count == 0
            ? new GetUsers.Result.Failure("Users not found.")
            : new GetUsers.Result.Success(users);
    }

    public async Task<UpdateUser.Result> UpdateUserAsync(
        UpdateUser.Request updateUserRequest,
        CancellationToken cancellationToken)
    {
        IUpdateUserRequest changes = updateUserRequest.Changes;
        var query = UserUpdateQuery.Build(builder => builder
            .WithId(changes.Id)
            .WithPassword(changes.Password?.Value)
            .WithName(changes.Name)
            .WithSurname(changes.Surname)
            .WithDateOfBirth(changes.DateOfBirth?.Value));

        IUser? previous = await FindUserByIdAsync(query.Id, cancellationToken);
        if (previous is null)
        {
            return new UpdateUser.Result.NotFound();
        }

        var previousKey = new UserQueryByNameAndSurname(previous.Name, previous.Surname);
        IUser? updated = await userRepository
            .UpdateUserAsync(query, cancellationToken);

        if (updated is null)
        {
            RemoveCachedUser(previous);
            return new UpdateUser.Result.NotFound();
        }

        if (previous.Name != updated.Name || previous.Surname != updated.Surname)
        {
            UpdateCachedNameGroup(previousKey, query.Id, null);
        }

        CacheUser(updated);
        return new UpdateUser.Result.Success("User updated successfully");
    }

    public async Task DeleteUserAsync(
        DeleteUser.Request deleteUserRequest,
        CancellationToken cancellationToken)
    {
        long id = deleteUserRequest.Target.Id;
        IUser? user = await FindUserByIdAsync(id, cancellationToken);

        await userRepository.DeleteUserAsync(id, cancellationToken);

        if (user is not null)
        {
            memoryCache.Remove(new UserQueryByNameAndSurname(user.Name, user.Surname));
            RemoveCachedUser(user);
        }
    }

    private async Task<IUser?> FindUserByIdAsync(long id, CancellationToken cancellationToken)
    {
        if (memoryCache.TryGetValue(id, out IUser? cached))
        {
            return cached;
        }

        IUser? user = await userRepository.QueryByIdAsync(id, cancellationToken);
        if (user is not null)
        {
            memoryCache.Set(id, user);
        }

        return user;
    }

    private void CacheUser(IUser user)
    {
        long id = user.UserId.Value;
        memoryCache.Set(id, user);
        UpdateCachedNameGroup(new UserQueryByNameAndSurname(user.Name, user.Surname), id, user);
    }

    private void RemoveCachedUser(IUser user)
    {
        long id = user.UserId.Value;
        memoryCache.Remove(id);
        UpdateCachedNameGroup(new UserQueryByNameAndSurname(user.Name, user.Surname), id, null);
    }

    private void UpdateCachedNameGroup(UserQueryByNameAndSurname key, long id, IUser? user)
    {
        if (memoryCache.TryGetValue(key, out List<IUser>? users) is false || users is null)
        {
            return;
        }

        int index = users.FindIndex(existing => existing.UserId.Value == id);
        if (user is null)
        {
            if (index >= 0)
            {
                users.RemoveAt(index);
            }
        }
        else if (index >= 0)
        {
            users[index] = user;
        }
        else
        {
            users.Add(user);
        }
    }
}

using Itmo.HighLoad.Application.Model.Users.ValueObjects;

namespace Itmo.HighLoad.Application.Model.Users;

public interface IUserData : IUser
{
    UserId UserId { get; }
}
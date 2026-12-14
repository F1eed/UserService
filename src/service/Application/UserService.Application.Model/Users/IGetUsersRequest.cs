namespace Itmo.HighLoad.Application.Model.Users;

public interface IGetUsersRequest
{
    string Name { get; }

    string Surname { get; }
}

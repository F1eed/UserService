using Itmo.HighLoad.Application.Model.Users;

namespace UserService.Presentation.Grpc;

public sealed partial class CreateUserRequest : ICreateUserRequest
{
    IUser ICreateUserRequest.Entry => Entry;
}
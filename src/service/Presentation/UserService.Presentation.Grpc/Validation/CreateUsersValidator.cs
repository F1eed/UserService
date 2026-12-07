using FluentValidation;

namespace UserService.Presentation.Grpc.Validation;

public class CreateUsersValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUsersValidator()
    {
        RuleFor(x => x.Entry)
            .NotNull()
            .SetValidator(new UserValidator());
    }
}
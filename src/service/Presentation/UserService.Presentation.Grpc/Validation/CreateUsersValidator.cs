using FluentValidation;

namespace UserService.Presentation.Grpc.Validation;

public class CreateUsersValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUsersValidator()
    {
        RuleFor(x => x.Login)
            .MinimumLength(3).WithMessage("Login must be longer than 2 characters");

        RuleFor(x => x.Password)
            .MinimumLength(7).WithMessage("Password must be longer than 6 characters");

        RuleFor(x => x.BirthDate)
            .SetValidator(new DateValidator());
    }
}
using EmployeeManagement.API.DTOs;
using FluentValidation;
namespace EmployeeManagement.API.Validators;
public class CreateEmployeeDtoValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Salary).InclusiveBetween(0, 1000000);
        RuleFor(x => x.Department).NotEmpty().MaximumLength(50);
    }
}

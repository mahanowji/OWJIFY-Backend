using FluentValidation.TestHelper;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Application.Validators;
using OWJIFY.Domain.Enums;
using Xunit;

namespace OWJIFY.UnitTests.Validators;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    [Fact]
    public void Should_Pass_When_RegisterRequest_Is_Valid()
    {
        var model = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = UserRole.Customer
        };

        var result = _validator.TestValidate(model);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Fail_When_Email_Is_Invalid()
    {
        var model = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "not-an-email",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = UserRole.Customer
        };

        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Should_Fail_When_Passwords_Do_Not_Match()
    {
        var model = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "Password123!",
            ConfirmPassword = "DifferentPassword!",
            AccountType = UserRole.Customer
        };

        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Operator)]
    public void Should_Prevent_Registration_As_Admin_Or_Operator(UserRole invalidRole)
    {
        var model = new RegisterRequest
        {
            FullName = "Hacker User",
            Email = "hacker@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = invalidRole
        };

        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.AccountType);
    }

    [Theory]
    [InlineData(UserRole.Customer)]
    [InlineData(UserRole.Professional)]
    public void Should_Allow_Registration_As_Customer_Or_Professional(UserRole validRole)
    {
        var model = new RegisterRequest
        {
            FullName = "Legit User",
            Email = "user@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = validRole
        };

        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.AccountType);
    }
}

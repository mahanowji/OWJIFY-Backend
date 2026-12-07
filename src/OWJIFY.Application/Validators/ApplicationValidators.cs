using FluentValidation;
using OWJIFY.Application.DTOs.Admin;
using OWJIFY.Application.DTOs.Advertisements;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Application.DTOs.Categories;
using OWJIFY.Application.DTOs.Conversations;
using OWJIFY.Application.DTOs.Profile;
using OWJIFY.Application.DTOs.Reports;
using OWJIFY.Application.DTOs.Reviews;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Application.DTOs.Support;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100).WithMessage("Full name cannot exceed 100 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(150).WithMessage("Email cannot exceed 150 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(6).WithMessage("Password must be at least 6 characters long.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Passwords do not match.");

        RuleFor(x => x.AccountType)
            .Must(type => type == UserRole.Customer || type == UserRole.Professional)
            .WithMessage("Registration is only permitted for Customer or Professional accounts. Admin and Operator accounts cannot be self-registered.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Current password is required.");
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(6).WithMessage("New password must be at least 6 characters.");
        RuleFor(x => x.ConfirmNewPassword).Equal(x => x.NewPassword).WithMessage("New passwords do not match.");
    }
}

public class ConvertToProfessionalRequestValidator : AbstractValidator<ConvertToProfessionalRequest>
{
    public ConvertToProfessionalRequestValidator()
    {
        RuleFor(x => x.ProfessionalHeadline)
            .NotEmpty().WithMessage("Professional headline is required.")
            .MaximumLength(150).WithMessage("Professional headline cannot exceed 150 characters.");

        RuleFor(x => x.ExperienceYears)
            .GreaterThanOrEqualTo(0).WithMessage("Experience years must be 0 or greater.");
    }
}

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100);
    }
}

public class CreateAdvertisementRequestValidator : AbstractValidator<CreateAdvertisementRequest>
{
    public CreateAdvertisementRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Category is required.");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Price must be 0 or greater.");
    }
}

public class CreateServiceRequestRequestValidator : AbstractValidator<CreateServiceRequestRequest>
{
    public CreateServiceRequestRequestValidator()
    {
        RuleFor(x => x.ProfessionalProfileId)
            .NotEmpty().WithMessage("Professional profile ID is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.");

        RuleFor(x => x.Budget)
            .GreaterThanOrEqualTo(0).When(x => x.Budget.HasValue).WithMessage("Budget must be 0 or greater.");
    }
}

public class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(x => x).Must(x => x.ServiceRequestId != Guid.Empty || (x.ProfessionalProfileId.HasValue && x.ProfessionalProfileId.Value != Guid.Empty))
            .WithMessage("Either ServiceRequestId or ProfessionalProfileId is required.");
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage("Overall rating must be between 1 and 5.");
        RuleFor(x => x.QualityRating).InclusiveBetween(1, 5).WithMessage("Quality rating must be between 1 and 5.");
        RuleFor(x => x.CommunicationRating).InclusiveBetween(1, 5).WithMessage("Communication rating must be between 1 and 5.");
        RuleFor(x => x.TimelinessRating).InclusiveBetween(1, 5).WithMessage("Timeliness rating must be between 1 and 5.");
        RuleFor(x => x.Comment).NotEmpty().WithMessage("Review comment is required.").MaximumLength(2000);
    }
}

public class CreateSupportTicketRequestValidator : AbstractValidator<CreateSupportTicketRequest>
{
    public CreateSupportTicketRequestValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().WithMessage("Subject is required.").MaximumLength(200);
        RuleFor(x => x.InitialMessage).NotEmpty().WithMessage("Initial message is required.");
    }
}

public class CreateReportRequestValidator : AbstractValidator<CreateReportRequest>
{
    public CreateReportRequestValidator()
    {
        RuleFor(x => x.TargetId).NotEmpty().WithMessage("Target identifier is required.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Reason is required.").MaximumLength(150);
        RuleFor(x => x.Details).NotEmpty().WithMessage("Details are required.");
    }
}

public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.ConversationId).NotEmpty().WithMessage("Conversation ID is required.");
        RuleFor(x => x.Content)
            .NotEmpty().When(x => x.Attachments == null || x.Attachments.Count == 0)
            .WithMessage("Message content cannot be empty when there are no attachments.");
    }
}

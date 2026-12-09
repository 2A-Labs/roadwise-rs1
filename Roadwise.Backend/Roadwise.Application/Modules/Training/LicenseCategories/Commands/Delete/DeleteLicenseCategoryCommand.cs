namespace Roadwise.Application.Modules.Training.LicenseCategories.Commands.Delete;

public sealed class DeleteLicenseCategoryCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}

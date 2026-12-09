namespace Roadwise.Application.Modules.Training.LicenseCategories.Queries.GetById;

public sealed class GetLicenseCategoryByIdQuery : IRequest<GetLicenseCategoryByIdQueryDto>
{
    public required int Id { get; init; }
}

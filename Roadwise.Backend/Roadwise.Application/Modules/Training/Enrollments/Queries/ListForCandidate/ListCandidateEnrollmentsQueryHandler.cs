namespace Roadwise.Application.Modules.Training.Enrollments.Queries.ListForCandidate;

public sealed class ListCandidateEnrollmentsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListCandidateEnrollmentsQuery, List<ListCandidateEnrollmentsQueryDto>>
{
    public async Task<List<ListCandidateEnrollmentsQueryDto>> Handle(ListCandidateEnrollmentsQuery request, CancellationToken ct)
    {
        return await ctx.Enrollments
            .AsNoTracking()
            .Where(x => x.CandidateId == request.CandidateId)
            .OrderByDescending(x => x.EnrolledAtUtc)
            .Select(x => new ListCandidateEnrollmentsQueryDto
            {
                Id = x.Id,
                TrainingPackageId = x.TrainingPackageId,
                TrainingPackageName = x.TrainingPackage!.Name,
                LicenseCategoryName = x.TrainingPackage.LicenseCategory!.Name,
                Price = x.Price,
                PaidAmount = x.Payments.Sum(p => p.Amount),
                CurrencyCode = x.TrainingPackage.Currency!.Code,
                EnrolledAtUtc = x.EnrolledAtUtc
            })
            .ToListAsync(ct);
    }
}

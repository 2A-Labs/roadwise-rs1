using Roadwise.Domain.Entities.Finance;

namespace Roadwise.Application.Modules.Finance.Payments.Commands.Create;

public sealed class CreatePaymentCommandHandler(IAppDbContext ctx, TimeProvider time)
    : IRequestHandler<CreatePaymentCommand, int>
{
    public async Task<int> Handle(CreatePaymentCommand request, CancellationToken ct)
    {
        var enrollment = await ctx.Enrollments
            .Where(x => x.Id == request.EnrollmentId)
            .Select(x => new
            {
                x.Price,
                IsPriceInKm = x.TrainingPackage!.Currency!.IsBase,
                PaidAmount = x.Payments.Sum(p => p.Amount)
            })
            .FirstOrDefaultAsync(ct);

        if (enrollment is null)
            throw new RoadwiseNotFoundException($"Upis (ID={request.EnrollmentId}) nije pronađen.");

        // Payments are only in KM for now; other currencies come with issue #15.
        if (!enrollment.IsPriceInKm)
            throw new RoadwiseConflictException("Uplata se može evidentirati samo za paket čija je cijena u KM.");

        var leftToPay = enrollment.Price - enrollment.PaidAmount;
        if (request.Amount > leftToPay)
            throw new RoadwiseConflictException($"Iznos je veći od preostalog duga ({leftToPay:0.00} KM).");

        var payment = new PaymentEntity
        {
            EnrollmentId = request.EnrollmentId,
            Amount = request.Amount,
            PaidAtUtc = time.GetUtcNow().UtcDateTime
        };

        ctx.Payments.Add(payment);
        await ctx.SaveChangesAsync(ct);

        return payment.Id;
    }
}

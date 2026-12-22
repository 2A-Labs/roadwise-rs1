namespace Roadwise.Application.Modules.Finance.Payments.Commands.Create;

/// <summary>
/// An instructor records a payment of a candidate for an enrolled package.
/// </summary>
public sealed class CreatePaymentCommand : IRequest<int>
{
    public int EnrollmentId { get; set; }

    /// <summary>Amount in KM, greater than 0 and not more than what is left to pay.</summary>
    public decimal Amount { get; set; }
}

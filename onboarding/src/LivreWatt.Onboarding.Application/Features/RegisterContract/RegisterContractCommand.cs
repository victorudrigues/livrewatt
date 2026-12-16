namespace LivreWatt.Onboarding.Application.Features.RegisterContract;

public sealed record RegisterContractCommand(
    string ConsumerUnitCode,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ContractedAverageMw,
    decimal PricePerMwh);

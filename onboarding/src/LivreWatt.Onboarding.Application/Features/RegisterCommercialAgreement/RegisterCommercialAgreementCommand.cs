namespace LivreWatt.Onboarding.Application.Features.RegisterCommercialAgreement;

public sealed record RegisterCommercialAgreementCommand(
    string ConsumerUnitCode,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ContractedAverageMw,
    decimal PricePerMwh);

namespace LivreWatt.Onboarding.IntegrationTests;

// Todas as classes marcadas com [Collection(OnboardingCollection.Name)] dividem
// a mesma fixture: os containers sobem uma vez só, não uma vez por classe.
[CollectionDefinition(Name)]
public sealed class OnboardingCollection : ICollectionFixture<OnboardingApiFixture>
{
    public const string Name = "Onboarding";
}

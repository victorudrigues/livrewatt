using LivreWatt.Onboarding.Domain.Actors;

namespace LivreWatt.Onboarding.Application.Abstractions;

// Quem está executando o caso de uso. A aplicação não sabe de onde vem (token, mensagem,
// tarefa agendada); quem implementa decide.
public interface ICurrentUser
{
    Actor Actor { get; }
}

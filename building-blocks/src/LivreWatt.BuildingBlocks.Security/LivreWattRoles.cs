namespace LivreWatt.BuildingBlocks.Security;

// Perfis do LivreWatt, com o mesmo nome dos realm roles do Keycloak.
// Cada usuário tem um perfil só; a hierarquia (gestor inclui operador, que inclui leitura)
// fica nas políticas, não no provedor de identidade, para valer com qualquer provedor.
public static class LivreWattRoles
{
    public const string Leitura = "leitura";
    public const string Operador = "operador";
    public const string Gestor = "gestor";
}

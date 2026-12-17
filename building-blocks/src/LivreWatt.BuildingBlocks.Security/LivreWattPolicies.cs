namespace LivreWatt.BuildingBlocks.Security;

// Políticas de autorização usadas pelos endpoints. O endpoint diz o que exige
// (ler, operar, gerir) e não quais perfis aceita: se a matriz mudar, muda só aqui.
public static class LivreWattPolicies
{
    // Consultar: leitura, operador e gestor.
    public const string CanRead = "CanRead";

    // Operar o ciclo (solicitar, validar, registrar CCV, ativar, registrar acordo): operador e gestor.
    public const string CanOperate = "CanOperate";

    // Levar a um estado final sem volta (rejeitar, cancelar): só gestor.
    public const string CanManage = "CanManage";
}

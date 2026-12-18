-- Login próprio da aplicação, para o Onboarding não usar o sa. Idempotente: roda a cada
-- "docker compose up" e mantém a senha igual à do .env. A senha chega pela variável de
-- ambiente SQL_APP_PASSWORD, que o sqlcmd expõe como $(SQL_APP_PASSWORD) (não pode ter aspas simples).
SET NOCOUNT ON;

IF DB_ID(N'LivreWattOnboarding') IS NULL
    CREATE DATABASE LivreWattOnboarding;
GO

-- CREATE/ALTER LOGIN não aceitam variável na senha, por isso o SQL dinâmico.
DECLARE @sql nvarchar(max) =
    CASE WHEN SUSER_ID(N'livrewatt_app') IS NULL
         THEN N'CREATE LOGIN livrewatt_app WITH PASSWORD = N''$(SQL_APP_PASSWORD)'', CHECK_POLICY = ON, DEFAULT_DATABASE = LivreWattOnboarding;'
         ELSE N'ALTER LOGIN livrewatt_app WITH PASSWORD = N''$(SQL_APP_PASSWORD)'';'
    END;
EXEC sys.sp_executesql @sql;
GO

USE LivreWattOnboarding;
GO

IF USER_ID(N'livrewatt_app') IS NULL
    CREATE USER livrewatt_app FOR LOGIN livrewatt_app;

-- db_owner só neste banco: em desenvolvimento o próprio serviço aplica as migrations ao subir.
-- Em produção, migration e execução usam identidades separadas (ADR 0006).
IF IS_ROLEMEMBER(N'db_owner', N'livrewatt_app') = 0
    ALTER ROLE db_owner ADD MEMBER livrewatt_app;
GO

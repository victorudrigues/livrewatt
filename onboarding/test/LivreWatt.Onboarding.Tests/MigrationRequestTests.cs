using LivreWatt.Onboarding.Domain.Actors;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using System;
using System.Collections.Generic;
using System.Text;

namespace LivreWatt.Onboarding.Tests
{
    public class MigrationRequestTests
    {
        // Data fixa: o teste dá o mesmo resultado em qualquer dia em que rodar.
        private static readonly DateOnly Today = new(2026, 12, 10);
        private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        private static readonly Actor By = new("u-operador", "Operador Teste");

        [Theory]
        [InlineData(0)]
        [InlineData(30)]
        [InlineData(89)]
        public void Rejeita_migracao_com_menos_de_90_dias(int dias)
        {
            var ex = Assert.Throws<DomainException>(() =>
                MigrationRequest.Create("UC-001", Today.AddDays(dias), Today, Now, By));

            Assert.Equal("A migração exige 90 dias de antecedência.", ex.Message);
        }

        [Theory]
        [InlineData(90)]
        [InlineData(91)]
        [InlineData(365)]
        public void Aceita_migracao_com_90_dias_ou_mais(int dias)
        {
            var request = MigrationRequest.Create("UC-001", Today.AddDays(dias), Today, Now, By);

            Assert.Equal(Today.AddDays(dias), request.MigrationDate);
            Assert.NotEqual(Guid.Empty, request.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Rejeita_unidade_consumidora_vazia(string? codigo)
        {
            Assert.Throws<DomainException>(() =>
                MigrationRequest.Create(codigo!, Today.AddDays(90), Today, Now, By));
        }

        [Fact]
        public void Remove_espacos_do_codigo_da_unidade()
        {
            var request = MigrationRequest.Create("  UC-001  ", Today.AddDays(90), Today, Now, By);

            Assert.Equal("UC-001", request.ConsumerUnitCode);
        }
    }
}

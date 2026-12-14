using System;
using System.Collections.Generic;
using System.Text;

namespace LivreWatt.Onboarding.Domain.Request
{
    public sealed class MigrationRequest
    {
        public Guid Id { get; private set; }
        public string ConsumerUnitCode { get; private set; }
        public DateOnly MigrationDate { get; private set; }

        private MigrationRequest(Guid id, string consumerUnitCode, DateOnly migrationDate)
        {
            Id = id;
            ConsumerUnitCode = consumerUnitCode;
            MigrationDate = migrationDate;
        }

        public static MigrationRequest Create(string code, DateOnly date, DateOnly today)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new DomainException("Informe a unidade consumidora.");

            if (date < today.AddDays(90))
                throw new DomainException("A migração exige 90 dias de antecedência.");

            return new MigrationRequest(Guid.NewGuid(), code.Trim(), date);
        }
    }
}

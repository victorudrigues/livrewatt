using System;
using System.Collections.Generic;
using System.Text;

namespace LivreWatt.Onboarding.Domain
{
    public sealed class DomainException(string message) : Exception(message);
}

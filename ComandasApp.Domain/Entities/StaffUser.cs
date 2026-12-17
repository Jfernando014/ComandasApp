using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Security;

namespace ComandasApp.Domain.Entities
{
    public class StaffUser
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public StaffRole Role { get; private set; }
        public string PinHash { get; private set; } = string.Empty;
        public string PinSalt { get; private set; } = string.Empty;
        public bool IsActive { get; private set; }
        public DateTime CreatedAt { get; private set; }

        private StaffUser() { } // Para EF Core

        private StaffUser(string name, StaffRole role, string pinHash, string pinSalt)
        {
            Id = Guid.NewGuid();
            Name = name;
            Role = role;
            PinHash = pinHash;
            PinSalt = pinSalt;
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
        }

        public static StaffUser Create(string name, StaffRole role, string rawPin)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("El nombre del integrante es obligatorio.");

            var (hash, salt) = PinHasher.HashPin(rawPin);
            return new StaffUser(name.Trim(), role, hash, salt);
        }

        public bool VerifyPin(string rawPin) => PinHasher.VerifyPin(rawPin, PinHash, PinSalt);

        public void UpdateDetails(string name, StaffRole role)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("El nombre del integrante es obligatorio.");

            Name = name.Trim();
            Role = role;
        }

        public void UpdatePin(string newRawPin)
        {
            var (hash, salt) = PinHasher.HashPin(newRawPin);
            PinHash = hash;
            PinSalt = salt;
        }

        public void ToggleActive()
        {
            IsActive = !IsActive;
        }
    }
}

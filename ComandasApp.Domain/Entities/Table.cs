using ComandasApp.Domain.Common.Exceptions;

namespace ComandasApp.Domain.Entities
{
    public class Table
    {
        public Guid Id { get; private set; }
        public int Number { get; private set; }
        public string Code { get; private set; } = string.Empty;
        public int Capacity { get; private set; }
        public bool IsActive { get; private set; }

        private Table() { } // Para EF Core

        private Table(int number, string code, int capacity)
        {
            Id = Guid.NewGuid();
            Number = number;
            Code = code;
            Capacity = capacity;
            IsActive = true;
        }

        public static Table Create(int number, int capacity = 4, string? code = null)
        {
            if (number <= 0)
                throw new DomainException("El número de mesa debe ser mayor a cero.");

            if (capacity <= 0)
                throw new DomainException("La capacidad de la mesa debe ser mayor a cero.");

            var normalizedCode = string.IsNullOrWhiteSpace(code)
                ? $"M{number}"
                : code.Trim().ToUpperInvariant();

            return new Table(number, normalizedCode, capacity);
        }

        public void UpdateDetails(int capacity, string? code = null)
        {
            if (capacity <= 0)
                throw new DomainException("La capacidad de la mesa debe ser mayor a cero.");

            Capacity = capacity;

            if (!string.IsNullOrWhiteSpace(code))
                Code = code.Trim().ToUpperInvariant();
        }

        public void SetActive(bool isActive)
        {
            IsActive = isActive;
        }

        public void ToggleActive()
        {
            IsActive = !IsActive;
        }
    }
}

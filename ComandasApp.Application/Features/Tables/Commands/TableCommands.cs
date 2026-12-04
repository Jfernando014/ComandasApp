using ComandasApp.Application.Interfaces.Repositories;
using ComandasApp.Contracts.Tables;
using ComandasApp.Domain.Common.Exceptions;
using ComandasApp.Domain.Entities;
using MediatR;

namespace ComandasApp.Application.Features.Tables.Commands
{
    public record CreateTableCommand(int Number, int Capacity = 4, string? Code = null) : IRequest<TableDto>;

    public class CreateTableCommandHandler : IRequestHandler<CreateTableCommand, TableDto>
    {
        private readonly ITableRepository _tableRepository;

        public CreateTableCommandHandler(ITableRepository tableRepository)
        {
            _tableRepository = tableRepository;
        }

        public async Task<TableDto> Handle(CreateTableCommand request, CancellationToken cancellationToken)
        {
            var existing = await _tableRepository.GetByNumberAsync(request.Number, cancellationToken);
            if (existing != null)
                throw new DomainException($"Ya existe una mesa con el número {request.Number}.");

            var table = Table.Create(request.Number, request.Capacity, request.Code);
            await _tableRepository.AddAsync(table, cancellationToken);
            await _tableRepository.SaveChangesAsync(cancellationToken);

            return new TableDto
            {
                Id = table.Id,
                Number = table.Number,
                Code = table.Code,
                Capacity = table.Capacity,
                IsActive = table.IsActive,
                Status = "Libre"
            };
        }
    }

    public record UpdateTableCommand(Guid TableId, int Capacity, string? Code = null) : IRequest<TableDto>;

    public class UpdateTableCommandHandler : IRequestHandler<UpdateTableCommand, TableDto>
    {
        private readonly ITableRepository _tableRepository;

        public UpdateTableCommandHandler(ITableRepository tableRepository)
        {
            _tableRepository = tableRepository;
        }

        public async Task<TableDto> Handle(UpdateTableCommand request, CancellationToken cancellationToken)
        {
            var table = await _tableRepository.GetByIdAsync(request.TableId, cancellationToken)
                ?? throw new DomainException("Mesa no encontrada.");

            table.UpdateDetails(request.Capacity, request.Code);
            await _tableRepository.UpdateAsync(table, cancellationToken);
            await _tableRepository.SaveChangesAsync(cancellationToken);

            return new TableDto
            {
                Id = table.Id,
                Number = table.Number,
                Code = table.Code,
                Capacity = table.Capacity,
                IsActive = table.IsActive,
                Status = "Libre"
            };
        }
    }

    public record ToggleTableActiveCommand(Guid TableId) : IRequest<bool>;

    public class ToggleTableActiveCommandHandler : IRequestHandler<ToggleTableActiveCommand, bool>
    {
        private readonly ITableRepository _tableRepository;

        public ToggleTableActiveCommandHandler(ITableRepository tableRepository)
        {
            _tableRepository = tableRepository;
        }

        public async Task<bool> Handle(ToggleTableActiveCommand request, CancellationToken cancellationToken)
        {
            var table = await _tableRepository.GetByIdAsync(request.TableId, cancellationToken)
                ?? throw new DomainException("Mesa no encontrada.");

            table.ToggleActive();
            await _tableRepository.UpdateAsync(table, cancellationToken);
            await _tableRepository.SaveChangesAsync(cancellationToken);

            return table.IsActive;
        }
    }
}

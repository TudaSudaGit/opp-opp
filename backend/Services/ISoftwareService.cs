using bugtracker.Dtos;

namespace bugtracker.Services;

public interface ISoftwareService
{
    Task<List<SoftwareDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<SoftwareDto?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<SoftwareDto> CreateAsync(CreateSoftwareRequest request, CancellationToken cancellationToken);
}
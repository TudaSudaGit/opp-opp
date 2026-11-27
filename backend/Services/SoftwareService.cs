using bugtracker.Data;
using bugtracker.Dtos;
using bugtracker.Entities;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Services;

public sealed class SoftwareService : ISoftwareService
{
    private readonly AppDbContext _context;

    public SoftwareService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<SoftwareDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.Software
            .AsNoTracking()
            .OrderBy(software => software.Id)
            .Select(software => new SoftwareDto(
                software.Id,
                software.Name,
                software.Description,
                software.CurrentVersion,
                software.RepositoryUrl))
            .ToListAsync(cancellationToken);
    }

    public async Task<SoftwareDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.Software
            .AsNoTracking()
            .Where(software => software.Id == id)
            .Select(software => new SoftwareDto(
                software.Id,
                software.Name,
                software.Description,
                software.CurrentVersion,
                software.RepositoryUrl))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<SoftwareDto> CreateAsync(CreateSoftwareRequest request, CancellationToken cancellationToken)
    {
        var software = new Software
        {
            Name = request.Name,
            Description = request.Description,
            CurrentVersion = request.CurrentVersion,
            RepositoryUrl = request.RepositoryUrl
        };

        _context.Software.Add(software);
        await _context.SaveChangesAsync(cancellationToken);

        return new SoftwareDto(
            software.Id,
            software.Name,
            software.Description,
            software.CurrentVersion,
            software.RepositoryUrl);
    }
}
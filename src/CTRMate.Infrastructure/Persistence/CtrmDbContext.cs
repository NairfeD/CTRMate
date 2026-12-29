using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Persistence;

public class CtrmDbContext(DbContextOptions<CtrmDbContext> options) : DbContext(options)
{
}

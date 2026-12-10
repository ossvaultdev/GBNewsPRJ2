using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GBNews_PRJ1.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<DprmWorkspace> DprmWorkspaces => Set<DprmWorkspace>();
    public DbSet<DprmApiRequest> DprmApiRequests => Set<DprmApiRequest>();
    public DbSet<DprmAcquisitionResult> DprmAcquisitionResults => Set<DprmAcquisitionResult>();
    public DbSet<DprmTransformationDataSet> DprmTransformationDataSets => Set<DprmTransformationDataSet>();
}

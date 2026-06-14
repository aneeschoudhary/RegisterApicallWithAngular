using Microsoft.EntityFrameworkCore;
using RegisterApicallWithAngular.Model;
namespace RegisterApicallWithAngular.Data;
public class StudentDbContext:DbContext
{
    public StudentDbContext(DbContextOptions<StudentDbContext> options) : base(options) 
    {
        
    }
     public DbSet<Student> Students {  get; set; }
}

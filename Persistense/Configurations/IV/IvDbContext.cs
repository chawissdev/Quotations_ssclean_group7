using Application.Interfaces;
using Domain.Entities.IV;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Persistense
{
    public partial class CleanDbContext : DbContext, ICleanDbContext
    {
        public DbSet<IvServiceItem> ivServiceItem { get; set; }
    }
}

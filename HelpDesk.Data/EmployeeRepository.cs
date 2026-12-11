using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using HelpDesk.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<List<HelpDesk.Core.Employee>> GetActiveAsync()
        {
            using DBContext db = new DBContext(_connectionString);
            List<Models.Employee> rows = await db.Employees.Where(e => e.IsDeleted == false).ToListAsync();
            List<HelpDesk.Core.Employee> result = new List<HelpDesk.Core.Employee>();

            foreach (Models.Employee row in rows)
            {
                HelpDesk.Core.Employee item = new HelpDesk.Core.Employee();
                item.Id = row.Id;
                item.FullName = row.FullName;
                item.Position = row.Position;
                item.Department = row.Department;
                item.IsDeleted = row.IsDeleted;
                result.Add(item);
            }

            return result;
        }

        public async Task<HelpDesk.Core.Employee> GetByIdAsync(int id)
        {
            using DBContext db = new DBContext(_connectionString);
            Models.Employee row = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (row == null)
            {
                return null;
            }

            HelpDesk.Core.Employee item = new HelpDesk.Core.Employee();
            item.Id = row.Id;
            item.FullName = row.FullName;
            item.Position = row.Position;
            item.Department = row.Department;
            item.IsDeleted = row.IsDeleted;
            return item;
        }

        public async Task SoftDeleteAsync(int id)
        {
            using DBContext db = new DBContext(_connectionString);
            Models.Employee row = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (row != null)
            {
                row.IsDeleted = true;
                await db.SaveChangesAsync();
            }
        }
    }
}

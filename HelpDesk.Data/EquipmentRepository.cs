using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using HelpDesk.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data
{
    public class EquipmentRepository : IEquipmentRepository
    {
        private readonly string _connectionString;

        public EquipmentRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<List<HelpDesk.Core.Equipment>> GetActiveAsync()
        {
            using DBContext db = new DBContext(_connectionString);
            List<Models.Equipment> rows = await db.Equipment.Where(e => e.IsDeleted == false).ToListAsync();
            List<HelpDesk.Core.Equipment> result = new List<HelpDesk.Core.Equipment>();

            foreach (Models.Equipment row in rows)
            {
                HelpDesk.Core.Equipment item = new HelpDesk.Core.Equipment();
                item.Id = row.Id;
                item.InventoryNumber = row.InventoryNumber;
                item.Name = row.Name;
                item.Department = row.Department;
                item.IsDeleted = row.IsDeleted;
                result.Add(item);
            }

            return result;
        }

        public async Task<HelpDesk.Core.Equipment> GetByIdAsync(int id)
        {
            using DBContext db = new DBContext(_connectionString);
            Models.Equipment row = await db.Equipment.FirstOrDefaultAsync(e => e.Id == id);
            if (row == null)
            {
                return null;
            }

            HelpDesk.Core.Equipment item = new HelpDesk.Core.Equipment();
            item.Id = row.Id;
            item.InventoryNumber = row.InventoryNumber;
            item.Name = row.Name;
            item.Department = row.Department;
            item.IsDeleted = row.IsDeleted;
            return item;
        }
    }
}

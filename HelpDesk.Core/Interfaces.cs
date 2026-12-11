using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public interface ITicketRepository
    {
        Task<List<Ticket>> GetAllAsync(string statusFilter, string priorityFilter, int assigneeIdFilter, DateTimeOffset fromDate, DateTimeOffset toDate);
        Task<Ticket> GetByIdAsync(int id);
        Task<int> CreateAsync(Ticket ticket);
        Task UpdateAsync(Ticket ticket);
        Task ChangeStatusWithHistoryAsync(int ticketId, Status fromStatus, Status toStatus, DateTimeOffset changedAt, int changedById);
        Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId);
    }

    public interface IEmployeeRepository
    {
        Task<List<Employee>> GetActiveAsync();
        Task<Employee> GetByIdAsync(int id);
        Task SoftDeleteAsync(int id);
    }

    public interface IEquipmentRepository
    {
        Task<List<Equipment>> GetActiveAsync();
        Task<Equipment> GetByIdAsync(int id);
    }
}

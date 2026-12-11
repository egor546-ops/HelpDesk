using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HelpDesk.Core;
using HelpDesk.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HelpDesk.Data
{
    public class TicketRepository : ITicketRepository
    {
        private readonly string _connectionString;

        public TicketRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<List<HelpDesk.Core.Ticket>> GetAllAsync(string statusFilter, string priorityFilter, int assigneeIdFilter, DateTimeOffset fromDate, DateTimeOffset toDate)
        {
            using DBContext db = new DBContext(_connectionString);
            List<Models.Ticket> rows = await db.Tickets
                .Include(t => t.Author)
                .Include(t => t.Equipment)
                .Include(t => t.Assignee)
                .Include(t => t.TicketStatusHistories)
                .ToListAsync();

            List<HelpDesk.Core.Ticket> result = new List<HelpDesk.Core.Ticket>();

            foreach (Models.Ticket row in rows)
            {
                if (statusFilter != "" && row.Status != statusFilter)
                {
                    continue;
                }
                if (priorityFilter != "" && row.Priority != priorityFilter)
                {
                    continue;
                }
                if (assigneeIdFilter != 0 && row.AssigneeId != assigneeIdFilter)
                {
                    continue;
                }
                DateTimeOffset createdUtc = new DateTimeOffset(row.CreatedAt, TimeSpan.Zero);
                if (createdUtc < fromDate || createdUtc > toDate)
                {
                    continue;
                }

                HelpDesk.Core.Ticket item = MapToCore(row);
                result.Add(item);
            }

            return result;
        }

        public async Task<HelpDesk.Core.Ticket> GetByIdAsync(int id)
        {
            using DBContext db = new DBContext(_connectionString);
            Models.Ticket row = await db.Tickets
                .Include(t => t.Author)
                .Include(t => t.Equipment)
                .Include(t => t.Assignee)
                .Include(t => t.TicketStatusHistories)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (row == null)
            {
                return null;
            }

            HelpDesk.Core.Ticket item = MapToCore(row);
            return item;
        }

        public async Task<int> CreateAsync(HelpDesk.Core.Ticket ticket)
        {
            using DBContext db = new DBContext(_connectionString);
            using IDbContextTransaction tx = await db.Database.BeginTransactionAsync();

            try
            {
                Models.Ticket dbTicket = new Models.Ticket();
                dbTicket.AuthorId = ticket.AuthorId;
                dbTicket.EquipmentId = ticket.EquipmentId;
                if (ticket.AssigneeId > 0)
                {
                    dbTicket.AssigneeId = ticket.AssigneeId;
                }
                dbTicket.Title = ticket.Title;
                dbTicket.Description = ticket.Description;
                dbTicket.Priority = ticket.Priority.ToString();
                dbTicket.Status = ticket.Status.ToString();
                dbTicket.CreatedAt = ticket.CreatedAt.UtcDateTime;

                db.Tickets.Add(dbTicket);
                await db.SaveChangesAsync();

                Models.TicketStatusHistory history = new Models.TicketStatusHistory();
                history.TicketId = dbTicket.Id;
                history.FromStatus = null;
                history.ToStatus = ticket.Status.ToString();
                history.ChangedAt = ticket.CreatedAt.UtcDateTime;
                history.ChangedById = ticket.AuthorId;

                db.TicketStatusHistories.Add(history);
                await db.SaveChangesAsync();

                await tx.CommitAsync();
                return dbTicket.Id;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public async Task UpdateAsync(HelpDesk.Core.Ticket ticket)
        {
            using DBContext db = new DBContext(_connectionString);
            Models.Ticket existing = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticket.Id);
            if (existing != null)
            {
                existing.Title = ticket.Title;
                existing.Description = ticket.Description;
                existing.Priority = ticket.Priority.ToString();
                if (ticket.AssigneeId > 0)
                {
                    existing.AssigneeId = ticket.AssigneeId;
                }
                else
                {
                    existing.AssigneeId = null;
                }
                existing.EquipmentId = ticket.EquipmentId;
                await db.SaveChangesAsync();
            }
        }

        public async Task ChangeStatusWithHistoryAsync(int ticketId, Status fromStatus, Status toStatus, DateTimeOffset changedAt, int changedById)
        {
            using DBContext db = new DBContext(_connectionString);
            using IDbContextTransaction tx = await db.Database.BeginTransactionAsync();

            try
            {
                Models.Ticket existing = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
                if (existing != null)
                {
                    existing.Status = toStatus.ToString();
                    await db.SaveChangesAsync();
                }

                Models.TicketStatusHistory history = new Models.TicketStatusHistory();
                history.TicketId = ticketId;
                history.FromStatus = fromStatus.ToString();
                history.ToStatus = toStatus.ToString();
                history.ChangedAt = changedAt.UtcDateTime;
                history.ChangedById = changedById;

                db.TicketStatusHistories.Add(history);
                await db.SaveChangesAsync();

                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId)
        {
            using DBContext db = new DBContext(_connectionString);
            List<Models.Ticket> rows = await db.Tickets.ToListAsync();

            foreach (Models.Ticket row in rows)
            {
                bool isSameEmployee = row.AssigneeId == employeeId || row.AuthorId == employeeId;
                bool isOpen = row.Status == "New" || row.Status == "InProgress" || row.Status == "Resolved";
                if (isSameEmployee && isOpen)
                {
                    return true;
                }
            }

            return false;
        }

        private HelpDesk.Core.Ticket MapToCore(Models.Ticket row)
        {
            HelpDesk.Core.Ticket item = new HelpDesk.Core.Ticket();
            item.Id = row.Id;
            item.AuthorId = row.AuthorId;
            item.EquipmentId = row.EquipmentId;
            if (row.AssigneeId != null)
            {
                item.AssigneeId = row.AssigneeId.Value;
            }
            item.Title = row.Title;
            item.Description = row.Description;
            item.Priority = (Priority)Enum.Parse(typeof(Priority), row.Priority);
            item.Status = (Status)Enum.Parse(typeof(Status), row.Status);
            item.CreatedAt = new DateTimeOffset(row.CreatedAt, TimeSpan.Zero);

            if (row.Author != null)
            {
                item.AuthorName = row.Author.FullName;
            }
            if (row.Equipment != null)
            {
                item.EquipmentName = row.Equipment.Name;
            }
            if (row.Assignee != null)
            {
                item.AssigneeName = row.Assignee.FullName;
            }
            else
            {
                item.AssigneeName = "Не назначен";
            }

            foreach (Models.TicketStatusHistory h in row.TicketStatusHistories)
            {
                StatusHistory coreH = new StatusHistory();
                coreH.Id = h.Id;
                coreH.TicketId = h.TicketId;
                coreH.FromStatus = h.FromStatus;
                coreH.ToStatus = (Status)Enum.Parse(typeof(Status), h.ToStatus);
                coreH.ChangedAt = new DateTimeOffset(h.ChangedAt, TimeSpan.Zero);
                coreH.ChangedById = h.ChangedById;
                item.StatusHistory.Add(coreH);
            }

            return item;
        }
    }
}

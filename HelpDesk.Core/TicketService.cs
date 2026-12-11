using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class TicketService
    {
        private readonly ITicketRepository _ticketRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly SlaCalculator _slaCalculator;
        private readonly StatusTransitionValidator _transitionValidator;

        public TicketService(ITicketRepository ticketRepo, IEmployeeRepository employeeRepo)
        {
            _ticketRepo = ticketRepo;
            _employeeRepo = employeeRepo;
            _slaCalculator = new SlaCalculator();
            _transitionValidator = new StatusTransitionValidator();
        }

        public async Task<int> CreateTicketAsync(Ticket ticket, DateTimeOffset now)
        {
            bool isTitleEmpty = string.IsNullOrWhiteSpace(ticket.Title);
            if (isTitleEmpty)
            {
                throw new DomainException("Title: заголовок заявки не может быть пустым.");
            }

            int titleLength = ticket.Title.Length;
            if (titleLength > 200)
            {
                throw new DomainException("Title: длина заголовка не должна превышать 200 символов.");
            }

            if (ticket.Description != null)
            {
                int descLength = ticket.Description.Length;
                if (descLength > 2000)
                {
                    throw new DomainException("Description: длина описания не должна превышать 2000 символов.");
                }
            }

            bool isPriorityValid = Enum.IsDefined(typeof(Priority), ticket.Priority);
            if (!isPriorityValid)
            {
                throw new DomainException("Priority: указан неизвестный приоритет.");
            }

            ticket.Status = Status.New;
            ticket.CreatedAt = now;

            int createdId = await _ticketRepo.CreateAsync(ticket);
            return createdId;
        }

        public async Task AssignExecutorAsync(int ticketId, int executorId)
        {
            Ticket ticket = await _ticketRepo.GetByIdAsync(ticketId);
            if (ticket == null)
            {
                throw new NotFoundException("Заявка с указанным ID не найдена.");
            }

            if (_employeeRepo != null)
            {
                Employee employee = await _employeeRepo.GetByIdAsync(executorId);
                if (employee == null)
                {
                    throw new NotFoundException("Сотрудник не найден.");
                }
                if (employee.IsDeleted)
                {
                    throw new NotFoundException("Сотрудник удалён.");
                }
            }

            ticket.AssigneeId = executorId;
            await _ticketRepo.UpdateAsync(ticket);
        }

        public async Task ChangeStatusAsync(int ticketId, Status newStatus, int changedById, DateTimeOffset now)
        {
            Ticket ticket = await _ticketRepo.GetByIdAsync(ticketId);
            if (ticket == null)
            {
                throw new NotFoundException("Заявка с указанным ID не найдена.");
            }

            bool isAllowed = _transitionValidator.IsTransitionAllowed(ticket.Status, newStatus);
            if (!isAllowed)
            {
                throw new DomainException("Недопустимый переход статуса.");
            }

            Status oldStatus = ticket.Status;
            await _ticketRepo.ChangeStatusWithHistoryAsync(ticketId, oldStatus, newStatus, now, changedById);
            ticket.Status = newStatus;
        }

        public async Task<List<Ticket>> GetOverdueTicketsAsync(DateTimeOffset now)
        {
            List<Ticket> allTickets = await _ticketRepo.GetAllAsync("", "", 0, DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
            List<Ticket> overdueList = new List<Ticket>();

            foreach (Ticket ticket in allTickets)
            {
                bool isOverdue = _slaCalculator.IsOverdue(ticket.CreatedAt, ticket.Priority, ticket.Status, now);
                if (isOverdue)
                {
                    overdueList.Add(ticket);
                }
            }

            return overdueList;
        }

        public async Task<TicketStatistics> GetStatisticsAsync(DateTimeOffset now)
        {
            List<Ticket> allTickets = await _ticketRepo.GetAllAsync("", "", 0, DateTimeOffset.MinValue, DateTimeOffset.MaxValue);
            TicketStatistics stats = new TicketStatistics();

            Array allStatuses = Enum.GetValues(typeof(Status));
            foreach (Status st in allStatuses)
            {
                stats.CountByStatus[st] = 0;
            }

            double totalHours = 0;
            int resolvedCount = 0;

            foreach (Ticket ticket in allTickets)
            {
                int currentCount = stats.CountByStatus[ticket.Status];
                stats.CountByStatus[ticket.Status] = currentCount + 1;

                bool isOverdue = _slaCalculator.IsOverdue(ticket.CreatedAt, ticket.Priority, ticket.Status, now);
                if (isOverdue)
                {
                    stats.OverdueCount = stats.OverdueCount + 1;
                }

                foreach (StatusHistory entry in ticket.StatusHistory)
                {
                    if (entry.ToStatus == Status.Resolved)
                    {
                        TimeSpan duration = entry.ChangedAt - ticket.CreatedAt;
                        totalHours = totalHours + duration.TotalHours;
                        resolvedCount = resolvedCount + 1;
                        break;
                    }
                }
            }

            if (resolvedCount > 0)
            {
                double avg = totalHours / resolvedCount;
                stats.AverageResolutionHours = Math.Round(avg, 2);
            }

            return stats;
        }

        public async Task SoftDeleteEmployeeAsync(int employeeId)
        {
            Employee employee = await _employeeRepo.GetByIdAsync(employeeId);
            if (employee == null)
            {
                throw new NotFoundException("Сотрудник не найден.");
            }

            bool hasOpenTickets = await _ticketRepo.HasOpenTicketsForEmployeeAsync(employeeId);
            if (hasOpenTickets)
            {
                throw new DomainException("Невозможно удалить сотрудника: на него назначены незакрытые заявки.");
            }

            await _employeeRepo.SoftDeleteAsync(employeeId);
        }
    }
}

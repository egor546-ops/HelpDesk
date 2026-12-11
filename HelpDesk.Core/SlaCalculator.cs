using System;

namespace HelpDesk.Core
{
    public class SlaCalculator
    {
        public DateTimeOffset CalculateSlaDeadline(Ticket ticket)
        {
            return CalculateSlaDeadline(ticket.CreatedAt, ticket.Priority);
        }

        public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
        {
            if (priority == Priority.Critical)
            {
                return createdAt.AddMinutes(4);
            }
            if (priority == Priority.High)
            {
                return createdAt.AddHours(8);
            }
            if (priority == Priority.Normal)
            {
                return createdAt.AddHours(24);
            }
            if (priority == Priority.Low)
            {
                return createdAt.AddHours(72);
            }

            throw new DomainException("Неизвестный приоритет заявки.");
        }

        public bool IsOverdue(Ticket ticket, DateTimeOffset now)
        {
            if (ticket.Status == Status.Closed)
            {
                return false;
            }
            if (ticket.Status == Status.Cancelled)
            {
                return false;
            }
            if (ticket.Status == Status.Resolved)
            {
                return false;
            }

            DateTimeOffset deadline = CalculateSlaDeadline(ticket);
            bool result = now > deadline;
            return result;
        }
    }
}

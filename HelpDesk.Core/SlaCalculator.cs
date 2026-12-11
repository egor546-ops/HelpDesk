using System;

namespace HelpDesk.Core
{
    public class SlaCalculator
    {
        public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
        {
            if (priority == Priority.Critical)
            {
                return createdAt.AddHours(4);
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

        public bool IsOverdue(DateTimeOffset createdAt, Priority priority, Status status, DateTimeOffset now)
        {
            if (status == Status.Closed)
            {
                return false;
            }
            if (status == Status.Cancelled)
            {
                return false;
            }
            if (status == Status.Resolved)
            {
                return false;
            }

            DateTimeOffset deadline = CalculateSlaDeadline(createdAt, priority);
            bool result = now > deadline;
            return result;
        }
    }
}

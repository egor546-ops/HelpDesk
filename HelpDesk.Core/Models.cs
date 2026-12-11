using System;
using System.Collections.Generic;

namespace HelpDesk.Core
{
    public class Equipment
    {
        public int Id { get; set; }
        public string InventoryNumber { get; set; }
        public string Name { get; set; }
        public string Department { get; set; }
        public bool IsDeleted { get; set; }
    }

    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Position { get; set; }
        public string Department { get; set; }
        public bool IsDeleted { get; set; }
    }

    public class StatusHistory
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public string FromStatus { get; set; }
        public Status ToStatus { get; set; }
        public DateTimeOffset ChangedAt { get; set; }
        public int ChangedById { get; set; }
    }

    public class Ticket
    {
        public int Id { get; set; }
        public int AuthorId { get; set; }
        public int EquipmentId { get; set; }
        public int? AssigneeId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public Priority Priority { get; set; }
        public Status Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }

        public string AuthorName { get; set; }
        public string EquipmentName { get; set; }
        public string AssigneeName { get; set; }
        public List<StatusHistory> StatusHistory { get; set; }

        public Ticket()
        {
            Status = Status.New;
            StatusHistory = new List<StatusHistory>();
        }
    }

    public class TicketStatistics
    {
        public Dictionary<Status, int> CountByStatus { get; set; }
        public double AverageResolutionHours { get; set; }
        public int OverdueCount { get; set; }

        public TicketStatistics()
        {
            CountByStatus = new Dictionary<Status, int>();
        }
    }
}

using System;
using System.Collections.Generic;

namespace HelpDesk.Core
{
    public class StatusTransitionValidator
    {
        public bool IsTransitionAllowed(Status from, Status to)
        {
            if (from == Status.New && to == Status.InProgress)
            {
                return true;
            }
            if (from == Status.New && to == Status.Cancelled)
            {
                return true;
            }
            if (from == Status.InProgress && to == Status.Resolved)
            {
                return true;
            }
            if (from == Status.InProgress && to == Status.Cancelled)
            {
                return true;
            }
            if (from == Status.Resolved && to == Status.Closed)
            {
                return true;
            }

            return false;
        }

        public List<Status> GetAllowedTransitions(Status from)
        {
            List<Status> allowedList = new List<Status>();
            Array allStatuses = Enum.GetValues(typeof(Status));

            foreach (Status item in allStatuses)
            {
                bool isAllowed = IsTransitionAllowed(from, item);
                if (isAllowed)
                {
                    allowedList.Add(item);
                }
            }

            return allowedList;
        }
    }
}

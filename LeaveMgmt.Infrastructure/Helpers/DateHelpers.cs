using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeaveMgmt.Infrastructure.Helpers
{
    public static class DateHelpers
    {
        public static int BusinessDays(DateOnly start, DateOnly end)
        {
            if (end < start)
                return 0;

            int businessDays = 0;
            var current = start;

            while (current <= end)
            {
                // Exclude weekends
                if (current.DayOfWeek != DayOfWeek.Saturday &&
                    current.DayOfWeek != DayOfWeek.Sunday)
                {
                    businessDays++;
                }

                current = current.AddDays(1);
            }

            return businessDays;
        }
    }
}

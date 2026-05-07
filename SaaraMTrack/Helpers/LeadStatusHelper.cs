using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace SaaraMTrack.Helpers
{
    public static class LeadStatusHelper
    {
        private static readonly string[] Statuses =
        {
            "New",
            "Qualified",
            "Demo Scheduled",
            "Demo Completed",
            "Proposal Sent",
            "Negotiation",
            "Won",
            "Lost",
            "Implemented",
            "Paid"
        };

        public static IReadOnlyList<string> GetStatuses()
        {
            return Statuses;
        }

        public static List<SelectListItem> GetLeadStatusSelectList(bool includeAll = false)
        {
            var items = new List<SelectListItem>();

            if (includeAll)
            {
                items.Add(new SelectListItem { Text = "(All)", Value = "" });
            }

            items.AddRange(Statuses.Select(status => new SelectListItem
            {
                Text = status,
                Value = status
            }));

            return items;
        }
    }
}

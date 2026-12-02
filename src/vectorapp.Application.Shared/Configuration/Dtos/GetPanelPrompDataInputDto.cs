using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace vectorapp.Configuration.Dtos
{
    //this class makes fields for all of the potential date methods for fetching data
    public class GetPanelPrompDataInputDto
    {
        public Guid? PanelId { get; set; }
        public int? Month { get; set; }
        public int? Year { get; set; }
        public DateTime? DataDate { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// JSON object: keys = SQL parameter names (no @), values = selected value (ISO date string for date parameters).
        /// </summary>
        public string DynamicParameterValues { get; set; }

    }
}

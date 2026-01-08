using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EMS.Core.DTOs
{
    public record DashboardKpiLiteDto(
    int TotalEmployees,
    int ActiveEmployees
);
}

using System;

namespace vectorapp.crm.Dtos;

public class ContactMetricsDto
{
    public Guid Id { get; set; }

    public int NumOpportunities { get; set; }

    public int NumAppointments { get; set; }

    public int NumQuotes { get; set; }

    public int NumContracts { get; set; }

    public int NumServices { get; set; }

    public int NumAttachments { get; set; }

    public int NumEmails { get; set; }

    public int NumTextMessages { get; set; }

    public int NumAgentHistory { get; set; }
}

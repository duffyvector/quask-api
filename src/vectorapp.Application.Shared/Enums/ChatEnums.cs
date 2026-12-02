
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace vectorapp.Enums
{
    public enum ChatIntentType
    {
        Unknown = 0,
        ProductInfo = 1,
        ScheduleAppointment = 2,
        ExistingService = 3
    }

    public enum ChatConversationState
    {
        Greeting = 0,
        AnsweringQuestions = 1,
        CapturingName = 2,
        CapturingPhone = 3,
        CapturingEmail = 4,
        CapturingZip = 5,
        ValidatingServiceArea = 6,
        CapturingTimePreference = 7,
        ConfirmingLead = 8,
        OutOfServiceArea = 9,
        Completed = 10,
        Abandoned = 11
    }

    public enum ChatLeadStatus
    {
        Pending = 0,    // Bot collected, not yet reviewed
        Qualified = 1,  // Passed service area check
        Promoted = 2,   // Staff created an Appointment from it
        Rejected = 3,   // Spam / bad data / out of area
        Duplicate = 4   // Matched an existing open lead
    }

    public enum ChatLeadUrgency
    {
        Unknown = 0,
        Asap = 1,
        WithinMonth = 2,
        JustExploring = 3
    }

    public enum KnowledgeSourceType
    {
        WebCrawl = 0,
        Manual = 1,
        FAQ = 2,
        API = 3
    }

    public class WebCrawlRequest
    {
        public string DatasetId { get; set; }
        public string BaseUrlOverride { get; set; } // optional
        public bool ClearExistingChunks { get; set; }
        public bool CalculateEmbeddingsAfter { get; set; }
    }
}

namespace EventSystem.Api.DTOs.Reports;

public class SystemReportDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int TotalUsers { get; set; }
    public int TotalEvents { get; set; }
    public int PendingEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int ApprovedEvents { get; set; }
    public int RejectedEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int TotalRegistrations { get; set; }
    public int ConfirmedRegistrations { get; set; }
    public int CancelledRegistrations { get; set; }
    public int TotalAttendance { get; set; }
    public IReadOnlyList<MonthlyRegistrationDto> RegistrationsPerMonth { get; set; } = Array.Empty<MonthlyRegistrationDto>();
    public IReadOnlyList<CategoryEventCountDto> EventsPerCategory { get; set; } = Array.Empty<CategoryEventCountDto>();
}

public class MonthlyRegistrationDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class CategoryEventCountDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int EventCount { get; set; }
}

public class DashboardDto
{
    public string Role { get; set; } = string.Empty;
    public Dictionary<string, int> Metrics { get; set; } = new();
}

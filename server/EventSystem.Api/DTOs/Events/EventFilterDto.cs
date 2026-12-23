namespace EventSystem.Api.DTOs.Events;

public class EventFilterDto
{
    public string? Title { get; set; }
    public int? CategoryId { get; set; }
    public DateTime? Date { get; set; }
    public string? Location { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class AdminEventFilterDto
{
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

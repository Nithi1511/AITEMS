using AITEMS.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace AITEMS.Infrastructure.Time;

public class CompanyOptions
{
    public const string SectionName = "Company";

    /// <summary>Windows or IANA id of the time zone the company works in.</summary>
    public string TimeZoneId { get; set; } = "India Standard Time";
}

public class CompanyClock(IOptions<CompanyOptions> options, TimeProvider timeProvider) : IClock
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);

    public DateTime Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _zone).DateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);
}

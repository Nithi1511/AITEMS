using AITEMS.Application.Leave;
using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;
using AITEMS.Web.Models.Leave;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>What the two leave forms (my own leave, and an admin's entry for someone) have in common.</summary>
public abstract class LeaveFormControllerBase(ILeaveService leave) : ModalFormController
{
    protected ILeaveService Leave { get; } = leave;

    /// <summary>The working days the chosen dates use, shown under the form while it is filled in.</summary>
    [HttpGet]
    public IActionResult Days(DateOnly? fromDate, DayPortion fromPortion, DateOnly? toDate, DayPortion toPortion, bool multipleDays)
    {
        if (!multipleDays) (toDate, toPortion) = (fromDate, fromPortion); // a single day
        if (fromDate is null || toDate is null) return Content(string.Empty);
        try
        {
            var days = LeaveDayCalculator.CountDays(new LeaveSpan(fromDate.Value, fromPortion, toDate.Value, toPortion));
            return Content(days > 0 ? $"{LeaveText.Days(days)} of leave (Sundays and off Saturdays are not counted)." : "These dates contain no working days.");
        }
        catch (DomainException ex)
        {
            return Content(ex.Message);
        }
    }

    protected async Task<LeaveFormModel> WithLookupsAsync(LeaveFormModel model, CancellationToken cancellationToken)
    {
        model.LeaveTypes = await Leave.LeaveTypeLookupAsync(cancellationToken);
        return model;
    }
}

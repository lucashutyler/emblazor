using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class PaginationDemo
{
    [Inject] private PeopleStore People { get; set; } = default!;

    private const int PageSize = 6;

    [SupplyParameterFromQuery(Name = "page")] private int? RequestedPage { get; set; }

    [SupplyParameterFromQuery(Name = "other")] private int? RequestedOtherPage { get; set; }

    private int Page => Math.Max(1, RequestedPage ?? 1);

    private int OtherPage => Math.Clamp(RequestedOtherPage ?? 12, 1, 30);
}

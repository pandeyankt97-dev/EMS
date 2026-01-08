namespace EMS.Core.DTOs;

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record IdNameDto(int Id, string Name);

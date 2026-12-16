namespace LiveLearn.Catalog.Application.Dto;

// An object rather than a bare string, which MVC would send as text/plain.
public sealed record LectureVideoStatusDto(string Status);

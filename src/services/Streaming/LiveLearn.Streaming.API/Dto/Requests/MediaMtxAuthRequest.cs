namespace LiveLearn.Streaming.API.Dto.Requests;

// The body MediaMTX POSTs with authMethod: http (user, password, ip, id, query and userAgent are not used).
public sealed record MediaMtxAuthRequest(string Action, string Protocol, string Path, string? Token);

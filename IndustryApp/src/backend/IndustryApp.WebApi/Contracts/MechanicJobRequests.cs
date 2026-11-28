using IndustryApp.Application.Reports.Contracts;

namespace IndustryApp.WebApi.Contracts;

/// <summary>PUT /api/account/availability gövdesi (endpoint 10).</summary>
public sealed record SetAvailabilityRequest(bool IsAvailable) : ISetAvailabilityRequest;

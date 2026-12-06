namespace LineMonitor.Core.Models;

public record LineDto(int Id, string Name);
public record StationDto(int Id, int LineId, string Name, int? ModelGroupId = null);
public record ChannelDto(int Id, int StationId, int LineId, string Name, string? MacAddress, string? Status);

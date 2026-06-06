using Applications.Host.Application.Dtos;

namespace Applications.Host.Application;

public interface IPiiDetectionService
{
    Task<PiiDetectResponseDto> DetectAsync(string appId, string messageContent, CancellationToken cancellationToken = default);
}

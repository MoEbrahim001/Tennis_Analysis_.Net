
namespace Tennis.ViewModel;
public record AnalyzeResponseVm(string JobId,string Status);
public record ResultVm(string JobId,string Status,string? VideoUrl);

namespace Applications.Host.Domain.Enums;

public enum PiiDetectionMethod
{
    Regex = 0,
    Keyword = 1,
    LLM = 2
}

public enum PiiProcessingMethod
{
    Detect = 0,
    Desensitize = 1
}

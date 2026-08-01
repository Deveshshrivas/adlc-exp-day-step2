namespace OuterloopLabApi.Exceptions;

public sealed class RateProviderException : Exception
{
    public RateProviderException(string errorCode, string userMessage)
        : base(userMessage)
    {
        ErrorCode = errorCode;
        UserMessage = userMessage;
    }

    public string ErrorCode { get; }

    public string UserMessage { get; }
}

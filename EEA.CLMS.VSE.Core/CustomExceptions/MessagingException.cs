using System.Diagnostics.CodeAnalysis;

namespace EEA.CLMS.VSE.Core.CustomExceptions;

[ExcludeFromCodeCoverage]
public class MessagingException : Exception
{
    public MessagingException(string message, Exception ex) : base(message, ex)
    { }

    public MessagingException(string message) : base(message)
    { }
}

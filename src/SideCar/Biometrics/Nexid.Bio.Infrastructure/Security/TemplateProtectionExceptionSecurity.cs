using System.Security.Cryptography;

namespace Nexid.Bio.Security;

public sealed class TemplateProtectionExceptionSecurity(string message, Exception? innerException = null)
    : CryptographicException(message, innerException);

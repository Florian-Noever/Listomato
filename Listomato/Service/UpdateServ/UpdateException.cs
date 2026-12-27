namespace Listomato.Service.UpdateServ;

/// <summary>A newer version could not be looked for or loaded, for example without a network.</summary>
public sealed class UpdateException(string message, Exception innerException) : Exception(message, innerException);

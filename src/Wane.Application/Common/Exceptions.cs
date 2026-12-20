namespace Wane.Application.Common;

/// <summary>A request that cannot be accepted. Not used yet.</summary>
/// <param name="message">What was wrong, shown to the client.</param>
public class BadRequestException(string message) : Exception(message);

/// <summary>The change clashes with what exists, for example a unique value that is taken. Answered as 409.</summary>
/// <param name="message">What clashed, shown to the client.</param>
public class ConflictException(string message) : Exception(message);

/// <summary>A row was changed by another request after it was read, so the save was refused. Answered as 409.</summary>
/// <param name="message">What happened, shown to the client.</param>
public class ConcurrencyException(string message) : Exception(message);

/// <summary>The thing asked for does not exist. Answered as 404.</summary>
/// <param name="message">What was not found, shown to the client.</param>
public class NotFoundException(string message) : Exception(message);

/// <summary>The caller is known but may not do this, for example the code of a profile is missing or wrong. Answered as 403.</summary>
/// <param name="message">Why it was refused, shown to the client.</param>
public class ForbiddenException(string message) : Exception(message);

/// <summary>The caller could not be identified, or the credentials or token are not valid. Answered as 401.</summary>
/// <param name="message">Why it was refused. It must not say which part was wrong.</param>
public class UnauthorizedException(string message) : Exception(message);

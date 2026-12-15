namespace Wane.Application.Common;

public class BadRequestException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

public class NotFoundException(Guid id) : Exception($"Resource with id '{id}' was not found.");

public class UnauthorizedException(string message) : Exception(message);

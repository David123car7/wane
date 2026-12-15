namespace Wane.Application.Tests.Fakes;

using Wane.Application.Common.Abstractions;

/// <summary>
/// An <see cref="IHasher"/> with a visible, predictable result, so a test can tell the hash
/// from the plain password. The real hasher adds a random salt and cannot be compared like this.
/// </summary>
internal sealed class FakeHasher : IHasher
{
    public string HashPassword(string password) => "hashed:" + password;

    public bool VerifyHash(string hash, string password) => hash == HashPassword(password);
}

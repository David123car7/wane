public interface IHasher
{
    public string HashPassword(string password);
    public bool VerifyHash(string hash, string password);
}

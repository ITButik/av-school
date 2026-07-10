using AvSchool.Domain.Abstractions;
using BC = BCrypt.Net.BCrypt;

namespace AvSchool.Data.Auth;

public class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string plainTextPassword) => BC.HashPassword(plainTextPassword);

    public bool Verify(string plainTextPassword, string hash) => BC.Verify(plainTextPassword, hash);
}

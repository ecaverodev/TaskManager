using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure.Tests;

public class IdentityPasswordHasherTests
{
    private const string Password = "Passw0rd!";

    private readonly IdentityPasswordHasher _passwordHasher = new();

    [Fact]
    public void Hash_ProducesSaltedHashThatVerifies()
    {
        var firstHash  = _passwordHasher.Hash(Password);
        var secondHash = _passwordHasher.Hash(Password);

        firstHash.Should().NotBe(Password);
        firstHash.Should().NotBe(secondHash, "a random salt is used per hash");
        _passwordHasher.Verify(firstHash, Password).Should().BeTrue();
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("")]
    public void Verify_WithWrongPassword_ReturnsFalse(string wrongPassword)
    {
        _passwordHasher.Verify(_passwordHasher.Hash(Password), wrongPassword).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64-%%%")]
    public void Verify_WithCorruptedHash_ReturnsFalse(string corruptedHash)
    {
        _passwordHasher.Verify(corruptedHash, Password).Should().BeFalse();
    }
}

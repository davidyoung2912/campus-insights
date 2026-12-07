using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Tests;

public class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void A_hash_verifies_only_for_its_password()
    {
        var stored = _hasher.Hash("correct horse");
        Assert.StartsWith("pbkdf2$", stored);
        Assert.True(_hasher.Verify("correct horse", stored));
        Assert.False(_hasher.Verify("wrong horse", stored));
    }

    [Fact]
    public void Two_hashes_of_one_password_differ_because_the_salt_is_random() =>
        Assert.NotEqual(_hasher.Hash("same"), _hasher.Hash("same"));

    [Theory]
    [InlineData("")]
    [InlineData("plaintext")]
    [InlineData("pbkdf2$abc$AAAA$AAAA")]
    [InlineData("pbkdf2$600000$not base64!$AAAA")]
    [InlineData("pbkdf2$600000$AAAA$")]
    [InlineData("other$600000$AAAA$AAAA")]
    public void A_malformed_stored_value_never_verifies(string stored) => Assert.False(_hasher.Verify("x", stored));

    [Fact]
    public void The_demo_seed_hash_verifies_against_the_documented_demo_password()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "db", "seed", "01-synthetic-seed.sql"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var seed = File.ReadAllText(Path.Combine(dir!.FullName, "db", "seed", "01-synthetic-seed.sql"));
        var match = Regex.Match(seed, @"PasswordHash=N'(pbkdf2\$\d+\$[A-Za-z0-9+/=]+\$[A-Za-z0-9+/=]+)'");
        Assert.True(match.Success, "the seed sets PasswordHash for the demo users");
        Assert.True(_hasher.Verify(ApiFactory.DemoPassword, match.Groups[1].Value));
    }
}

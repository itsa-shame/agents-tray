using AgentsToolkit.Persistence.Configurations;

namespace AgentsToolkit.Persistence.Tests.Configurations;

public class SnakeCaseNamesTests
{
    [Theory]
    [InlineData("Id", "id")]
    [InlineData("AccountId", "account_id")]
    [InlineData("IsMain", "is_main")]
    [InlineData("DefaultConfigId", "default_config_id")]
    [InlineData("HTTPPort", "http_port")]
    [InlineData("Utf8Name", "utf8_name")]
    [InlineData("position", "position")]
    public void Names_become_snake_case(string name, string expected)
    {
        Assert.Equal(expected, SnakeCaseNames.ToSnakeCase(name));
    }
}

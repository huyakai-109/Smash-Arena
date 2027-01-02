using SmashArena.Common.Helpers;
using Xunit;

namespace SmashArena.Tests.Common
{
    public class PersonNameHelperTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [Trait("AC", "AC-3")]
        public void Label_ReturnsUserName_WhenDisplayNameIsBlank(string? displayName)
        {
            var label = PersonNameHelper.Label(displayName, "player1");

            Assert.Equal("player1", label);
        }
    }
}

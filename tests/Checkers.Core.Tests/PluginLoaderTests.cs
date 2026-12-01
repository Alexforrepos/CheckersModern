using Checkers.App;
using CheckersBase;
using CheckersRules;
using ExampleAgent;
using Xunit;

namespace Checkers.Core.Tests;

public sealed class PluginLoaderTests
{
    [Fact]
    public void AgentWinRateIsCalculatedFromAllCompletedGames()
    {
        var stats = new AgentStatistics { Wins = 3, Losses = 1, Draws = 1 };
        Assert.Equal(60.0, stats.WinRate);
    }

    [Fact]
    public void PluginLoaderFindsCompatibleAgentAndCreatesUsableInstance()
    {
        var pluginPath = typeof(MyFirstAgent).Assembly.Location;
        var agents = AgentCatalog.LoadPlugin(pluginPath);

        var agent = Assert.Single(agents);
        Assert.Equal("Пример пользовательского агента", agent.Name);

        var instance = agent.CreateBrain!();
        var board = Board.CreateStartingBoard();
        var move = instance.FindMotion(board, true);

        Assert.NotNull(move);
        Assert.Equal(MotionValidationEnum.VALID,
            Rules.FindValidMotions(board, true).ValidateMotion(move!));
    }
}

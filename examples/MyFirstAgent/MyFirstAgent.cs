using CheckersBase;
using CheckersBase.BrainBase;
using CheckersRules;

namespace ExampleAgent;

/// <summary>Пример пользовательского агента, который выбирает первый допустимый ход.</summary>
[BrainInfo(BrainName = "Пример пользовательского агента", Student = "Учебный пример")]
public sealed class MyFirstAgent : BrainBase
{
    public override Motion? FindMotion(Board board, bool isWhite)
    {
        var moves = Rules.FindValidMotions(board, isWhite).GetAllMotions();
        return moves.FirstOrDefault();
    }
}

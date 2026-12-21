using EternalGalaxy;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class EskinDialogueIntentTests
{
    [Theory]
    [InlineData("Что мне делать дальше?", "Unknown", "Objective")]
    [InlineData("Что мне сейчас делать?", "Unknown", "Objective")]
    [InlineData("С чего мне лучше начать?", "Unknown", "Objective")]
    [InlineData("Где получить разрешение на добычу?", "Unknown", "Permit")]
    [InlineData("А сколько?", "Permit", "Permit")]
    [InlineData("Как туда попасть?", "Permit", "Permit")]
    [InlineData("Сколько у меня кредитов?", "Permit", "Balance")]
    [InlineData("Сколько средств на счёте?", "Unknown", "Balance")]
    [InlineData("Что с последним поручением?", "Balance", "Orders")]
    [InlineData("А когда?", "Orders", "Orders")]
    [InlineData("Как нанять бригаду?", "Orders", "Assign")]
    [InlineData("Покажи карту колонии", "Unknown", "Map")]
    [InlineData("Привет!", "Unknown", "Help")]
    [InlineData("Почему небо голубое?", "Balance", "Unknown")]
    [InlineData("Купи чертёж корабля Керн и изготовь его", "Unknown", "KernBuild")]
    [InlineData("Подтверждаю", "KernBuild", "Confirm")]
    [InlineData("Отмена", "KernBuild", "Cancel")]
    public void UnderstandsRussianParaphrasesAndFollowUps(string input, string previous, string expected)
    {
        var actual = EskinDialogueIntent.Classify(input, Enum.Parse<EskinTopic>(previous));
        Assert.Equal(Enum.Parse<EskinTopic>(expected), actual);
    }
}

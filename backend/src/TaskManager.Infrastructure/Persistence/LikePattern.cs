namespace TaskManager.Infrastructure.Persistence;

public static class LikePattern
{
    public const string EscapeCharacter = "\\";
    private const string AnyText = "%";
    private static readonly string[] CharactersWithSpecialMeaning = [EscapeCharacter, "%", "_", "["];

    public static string Containing(string literalText)
    {
        var escapedText = CharactersWithSpecialMeaning.Aggregate(
            literalText,
            (text, specialCharacter) => text.Replace(specialCharacter, EscapeCharacter + specialCharacter));

        return AnyText + escapedText + AnyText;
    }
}

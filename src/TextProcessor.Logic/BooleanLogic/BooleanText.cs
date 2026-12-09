namespace TextProcessor.Logic.BooleanLogic;

/// <summary>Русские формы слов для подписей в UI.</summary>
public static class BooleanText
{
    public static string Plural(int count, string one, string few, string many)
    {
        int mod100 = count % 100;
        int mod10 = count % 10;

        if (mod100 is >= 11 and <= 14)
            return many;

        return mod10 switch
        {
            1 => one,
            2 or 3 or 4 => few,
            _ => many
        };
    }
}

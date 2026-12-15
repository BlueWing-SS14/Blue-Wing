namespace Content.Shared.Speech;

/// <summary>
/// Russian alphabet helpers for speech accents.
/// </summary>
public static class CyrillicText
{
    public const string Vowels = "аеёиоуыэюяАЕЁИОУЫЭЮЯ";

    public static bool IsCyrillic(char letter)
        => letter is (>= 'А' and <= 'Я') or (>= 'а' and <= 'я') or 'Ё' or 'ё';

    public static bool ContainsCyrillic(string text)
    {
        foreach (var letter in text)
        {
            if (IsCyrillic(letter))
                return true;
        }

        return false;
    }

    public static bool TryRotate(char letter, out char rotated)
    {
        // Rotate the contiguous 32-letter alphabet by half its length.
        // Leave Ё/ё unchanged so applying the substitution twice restores the original.
        var start = letter switch
        {
            >= 'А' and <= 'Я' => 'А',
            >= 'а' and <= 'я' => 'а',
            _ => '\0',
        };

        if (start == '\0')
        {
            rotated = letter;
            return false;
        }

        rotated = (char)(start + (letter - start + 16) % 32);
        return true;
    }
}

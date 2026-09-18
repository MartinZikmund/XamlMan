using System.Globalization;
using Windows.Storage;

namespace XamlMan.Services;

/// <summary>
/// Persists the high score in the app's local settings, falling back to a text file where local settings are
/// unavailable (e.g. unpackaged WinAppSDK).
/// </summary>
public sealed class HighScoreStore
{
    private const string SettingKey = "HighScore";
    private const string FileName = "highscore.txt";

    public int Load()
    {
        try
        {
            if (ApplicationData.Current.LocalSettings.Values.TryGetValue(SettingKey, out object? value) && value is int score)
            {
                return Math.Max(0, score);
            }

            return 0;
        }
        catch (Exception)
        {
            return LoadFromFile();
        }
    }

    public void Save(int score)
    {
        try
        {
            ApplicationData.Current.LocalSettings.Values[SettingKey] = score;
        }
        catch (Exception)
        {
            SaveToFile(score);
        }
    }

    private static string FilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XamlMan", FileName);

    private static int LoadFromFile()
    {
        try
        {
            string path = FilePath;
            if (File.Exists(path)
                && int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int score))
            {
                return Math.Max(0, score);
            }
        }
        catch (Exception)
        {
            // A missing or unreadable file means no high score yet.
        }

        return 0;
    }

    private static void SaveToFile(int score)
    {
        try
        {
            string path = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, score.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception)
        {
            // Persisting the high score is best effort.
        }
    }
}

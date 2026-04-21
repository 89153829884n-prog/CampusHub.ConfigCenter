namespace CampusHub.ConfigCenter.Configuration;

public class TextConfigurationProvider : ConfigurationProvider
{
    private readonly string _filePath;

    public TextConfigurationProvider(string filePath)
    {
        _filePath = filePath;
    }

    public override void Load()
    {
        var data = new Dictionary<string, string?>();

        if (File.Exists(_filePath))
        {
            var lines = File.ReadAllLines(_filePath);
            for (int i = 0; i < lines.Length - 1; i += 2)
            {
                var key = lines[i].Trim();
                var value = lines[i + 1].Trim();
                if (!string.IsNullOrEmpty(key))
                {
                    data[key] = value;
                }
            }
        }

        Data = data;
    }
}
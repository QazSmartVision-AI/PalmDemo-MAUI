using System.Text.Json;

namespace PalmDemo.Services;

public sealed record Person(string Id, string Name, DateTime EnrolledAt, List<byte[]> Templates);

/// <summary>One search result: an enrolled person and their best score.</summary>
public sealed record Match(Person Person, double Score);

/// <summary>Enrolled people: names and palm templates. 1:N search compares a probe with every template.</summary>
public sealed class PalmStore
{
    private static readonly string[] FirstNames =
    [
        "Aruzhan", "Alikhan", "Aigerim", "Nursultan", "Dana", "Timur", "Madina", "Yerlan",
        "Asel", "Daniyar", "Kamila", "Arman", "Zarina", "Bekzat", "Aliya", "Sanzhar",
        "Alex", "Maria", "David", "Emma", "Lucas", "Sofia", "Leo", "Mia",
    ];

    private static PalmStore? _shared;
    public static PalmStore Shared => _shared ??= new PalmStore(Path.Combine(FileSystem.AppDataDirectory, "palms.json"));

    private readonly string _file;
    private List<Person> _people = [];

    private PalmStore(string file)
    {
        _file = file;
        try
        {
            if (File.Exists(file))
                _people = (JsonSerializer.Deserialize<List<Person>>(File.ReadAllText(file)) ?? [])
                    .Where(p => p.Templates.Count > 0).ToList();
        }
        catch (JsonException)
        {
            // Unreadable: start empty.
        }
    }

    public IReadOnlyList<Person> People => _people;

    /// <summary>Case-insensitive lookup by name.</summary>
    public Person? Find(string name) =>
        _people.FirstOrDefault(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>A name that is already enrolled gets these as extra templates; otherwise a new person.</summary>
    public Person Enroll(string name, IReadOnlyList<byte[]> templates)
    {
        var existing = Find(name);
        var person = existing is null
            ? new Person(Guid.NewGuid().ToString(), name.Trim(), DateTime.Now, [.. templates])
            : existing with { Templates = [.. existing.Templates, .. templates] };
        Save(existing is null ? [.. _people, person] : _people.Select(p => p.Id == person.Id ? person : p).ToList());
        return person;
    }

    /// <summary>Up to maxResults people, highest score first. A person's score is their best template's.</summary>
    public async Task<List<Match>> SearchAsync(byte[] probe, int maxResults)
    {
        var people = _people;
        if (people.Count == 0) return [];
        var scores = await PalmService.ScoresAsync(probe, people.SelectMany(p => p.Templates).ToList());
        var next = 0;
        return people
            .Select(p => new Match(p, Enumerable.Range(0, p.Templates.Count).Max(_ => scores[next++])))
            .ToList()
            .OrderByDescending(m => m.Score)
            .Take(maxResults)
            .ToList();
    }

    public void Delete(string id) => Save(_people.Where(p => p.Id != id).ToList());

    public void Clear() => Save([]);

    /// <summary>Applies a change only if it can be saved.</summary>
    private void Save(List<Person> updated)
    {
        var temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(updated));
        File.Move(temp, _file, overwrite: true);
        _people = updated;
    }

    /// <summary>A random name that is not taken, so saving it creates a new person.</summary>
    public string RandomName()
    {
        while (true)
        {
            var name = $"{FirstNames[Random.Shared.Next(FirstNames.Length)]} {Random.Shared.Next(10, 100)}";
            if (Find(name) is null) return name;
        }
    }
}

namespace Emblazor.Sample.Data;

/// <summary>
/// The sample's stand-in for a table of people. Every component reads it fresh on each request, just as it would a
/// real database. The gallery is public, so <see cref="VisitorDataSets"/> gives each visitor one of their own.
/// </summary>
public sealed class PeopleStore
{
    private static readonly string[] FirstNames = ["Ada", "Grace", "Alan", "Katherine", "Linus", "Margaret", "Dennis", "Barbara", "Ken", "Frances", "Edsger", "Radia", "Tim", "Hedy", "Donald", "Joan", "John", "Shafi", "Guido", "Anita"];
    private static readonly string[] LastNames = ["Lovelace", "Hopper", "Turing", "Johnson", "Torvalds", "Hamilton", "Ritchie", "Liskov", "Thompson", "Allen", "Dijkstra", "Perlman", "Berners-Lee", "Lamarr", "Knuth", "Clarke", "Backus", "Goldwasser", "van Rossum", "Borg"];

    private readonly Lock _gate = new();
    private readonly List<Person> _people;

    public PeopleStore()
    {
        var random = new Random(42);
        _people = Enumerable.Range(1, 64).Select(id =>
        {
            var first = FirstNames[random.Next(FirstNames.Length)];
            var last = LastNames[random.Next(LastNames.Length)];
            return new Person
            {
                Id = id,
                Name = $"{first} {last}",
                Email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant().Replace(" ", "")}{id}@example.com",
                Department = (Department)random.Next(5),
                Salary = 45000 + random.Next(0, 120) * 1000,
                HiredOn = new DateOnly(2014, 1, 1).AddDays(random.Next(0, 4000)),
                Active = random.Next(6) > 0,
                OnCall = id % 9 == 0,
                NextReview = id % 4 == 0 ? null : new DateTime(2027, 1, 1).AddDays(id % 90).AddHours(id % 2 == 0 ? 14 : 0),
            };
        }).ToList();
    }

    /// <summary>A snapshot, so a request never sees another request's half-applied change.</summary>
    public IQueryable<Person> Query()
    {
        lock (_gate)
        {
            return _people.Select(p => p.Clone()).ToList().AsQueryable();
        }
    }

    public Person? Find(int id)
    {
        lock (_gate)
        {
            return _people.FirstOrDefault(p => p.Id == id)?.Clone();
        }
    }

    public void Save(Person person)
    {
        lock (_gate)
        {
            var index = _people.FindIndex(p => p.Id == person.Id);
            if (index >= 0)
            {
                _people[index] = person.Clone();
            }
        }
    }

    public Person Add(Person person)
    {
        lock (_gate)
        {
            var added = person.Clone();
            added.Id = _people.Count == 0 ? 1 : _people.Max(p => p.Id) + 1;
            _people.Add(added);
            return added.Clone();
        }
    }

    public bool Delete(int id)
    {
        lock (_gate)
        {
            return _people.RemoveAll(p => p.Id == id) > 0;
        }
    }
}

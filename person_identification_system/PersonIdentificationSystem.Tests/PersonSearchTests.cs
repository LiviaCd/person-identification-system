using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Repositories;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class PersonSearchTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly PersonRepository _persons;

    public PersonSearchTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, new FakeOrganization());
        _db.Database.EnsureCreated();
        _persons = new PersonRepository(_db);

        foreach (var name in new[] { "Ana Pop", "Mihai Popescu", "Ioana Rus" })
        {
            _persons.Add(Person.Register(name, null, Now));
        }

        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task Finds_names_that_contain_the_text_ignoring_case()
    {
        var found = await _persons.GetPageAsync(0, 10, "POP", CancellationToken.None);

        Assert.Equal(["Ana Pop", "Mihai Popescu"], found.Select(p => p.FullName));
        Assert.Equal(2, await _persons.CountAsync("POP", CancellationToken.None));
    }

    [Fact]
    public async Task Without_text_returns_everyone()
    {
        Assert.Equal(3, await _persons.CountAsync(null, CancellationToken.None));
        Assert.Equal(3, await _persons.CountAsync("  ", CancellationToken.None));
    }

    [Fact]
    public async Task A_page_holds_only_matching_names()
    {
        var found = await _persons.GetPageAsync(1, 1, "pop", CancellationToken.None);

        Assert.Equal("Mihai Popescu", Assert.Single(found).FullName);
    }
}

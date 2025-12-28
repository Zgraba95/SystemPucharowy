using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace TournamentAPI.Models;

public class User : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public string Status { get; set; } = "Planned";

    public int? BracketId { get; set; }
    public Bracket? Bracket { get; set; }
    public List<User> Participants { get; set; } = new();
}

public class Bracket
{
    public int Id { get; set; }
    public List<Match> Matches { get; set; } = new();
}

public class Match
{
    public int Id { get; set; }
    public int Round { get; set; }
    public string? Player1Id { get; set; }
    public User? Player1 { get; set; }
    public string? Player2Id { get; set; }
    public User? Player2 { get; set; }
    public string? WinnerId { get; set; }
    public User? Winner { get; set; }
}

public class AppDbContext : IdentityDbContext<User>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<Bracket> Brackets => Set<Bracket>();
    public DbSet<Match> Matches => Set<Match>();
}
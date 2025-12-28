using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using TournamentAPI.Models;
using HotChocolate.Authorization;

public class Mutation
{
    // Rejestracja i Logowanie

    public async Task<string> RegisterUser(
        string email,
        string firstName,
        string lastName,
        string password,
        [Service] UserManager<User> userManager)
    {
        var user = new User
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
            throw new GraphQLException(string.Join("; ", result.Errors.Select(e => e.Description)));

        return "Użytkownik zarejestrowany pomyślnie!";
    }

    public async Task<AuthPayload> Login(
        string email,
        string password,
        [Service] SignInManager<User> signInManager,
        [Service] UserManager<User> userManager)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
            throw new GraphQLException("Nieprawidłowy e-mail lub hasło.");

        var result = await signInManager.CheckPasswordSignInAsync(user, password, false);
        if (!result.Succeeded)
            throw new GraphQLException("Nieprawidłowy e-mail lub hasło.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("TwojBardzoDlugiKluczSzyfrujacy123_ZmienMnie!"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, user.Email!),
            new Claim(ClaimTypes.NameIdentifier, user.Id)
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: creds
        );

        return new AuthPayload
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            UserId = user.Id
        };
    }

    // --- LOGIKA TURNIEJOWA ---

    [Authorize]
    public async Task<Tournament> CreateTournament(string name, [Service] AppDbContext context)
    {
        var tournament = new Tournament
        {
            Name = name,
            StartDate = DateTime.UtcNow,
            Status = "Planned"
        };

        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync();
        return tournament;
    }

    [Authorize] // Metoda addParticipant z diagramu
    public async Task<Tournament> AddParticipant(int tournamentId, string userId, [Service] AppDbContext context)
    {
        var tournament = await context.Tournaments
            .Include(t => t.Participants)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        var user = await context.Users.FindAsync(userId);

        if (tournament == null || user == null)
            throw new GraphQLException("Nie znaleziono turnieju lub użytkownika.");

        if (tournament.Participants.Any(p => p.Id == userId))
            throw new GraphQLException("Użytkownik jest już dodany do tego turnieju.");

        tournament.Participants.Add(user);
        await context.SaveChangesAsync();
        return tournament;
    }

    [Authorize] // Metoda start() z diagramu
    public async Task<Tournament> StartTournament(int tournamentId, [Service] AppDbContext context)
    {
        var tournament = await context.Tournaments.FindAsync(tournamentId);
        if (tournament == null) throw new GraphQLException("Turniej nie istnieje.");
        tournament.Status = "InProgress";
        await context.SaveChangesAsync();
        return tournament;
    }

    [Authorize] // Metoda finish() z diagramu
    public async Task<Tournament> FinishTournament(int tournamentId, [Service] AppDbContext context)
    {
        var tournament = await context.Tournaments.FindAsync(tournamentId);
        if (tournament == null) throw new GraphQLException("Turniej nie istnieje.");
        tournament.Status = "Finished";
        await context.SaveChangesAsync();
        return tournament;
    }

    [Authorize] // Metoda generateBracket z diagramu
    public async Task<Bracket> GenerateBracket(int tournamentId, [Service] AppDbContext context)
    {
        var tournament = await context.Tournaments
            .Include(t => t.Participants)
            .FirstOrDefaultAsync(t => t.Id == tournamentId);

        if (tournament == null || tournament.Participants.Count < 2)
            throw new GraphQLException("Turniej musi mieć minimum 2 uczestników.");

        var bracket = new Bracket();
        var participants = tournament.Participants.ToList();

        // Generujemy pierwszą rundę
        for (int i = 0; i < participants.Count - 1; i += 2)
        {
            bracket.Matches.Add(new Match
            {
                Round = 1,
                Player1 = participants[i],
                Player1Id = participants[i].Id,
                Player2 = participants[i + 1],
                Player2Id = participants[i + 1].Id
            });
        }

        tournament.Bracket = bracket;
        tournament.Status = "InProgress";
        await context.SaveChangesAsync();
        return bracket;
    }

    [Authorize] // Metoda play(winner) z diagramu z logiką awansu do kolejnych rund
    public async Task<Match> Play(int matchId, string winnerId, [Service] AppDbContext context)
    {
        var match = await context.Matches
            .Include(m => m.Player1).Include(m => m.Player2)
            .FirstOrDefaultAsync(m => m.Id == matchId);

        if (match == null) throw new GraphQLException("Mecz nie istnieje.");

        var bracket = await context.Brackets
            .Include(b => b.Matches)
            .FirstOrDefaultAsync(b => b.Matches.Any(m => m.Id == matchId));

        var winner = await context.Users.FindAsync(winnerId);
        if (winner == null) throw new GraphQLException("Zwycięzca nie istnieje.");

        if (match.Player1Id != winnerId && match.Player2Id != winnerId)
            throw new GraphQLException("Zwycięzca musi być jednym z graczy w tym meczu.");

        match.Winner = winner;
        match.WinnerId = winnerId;
        await context.SaveChangesAsync();

        //  Automatyczne tworzenie par w kolejnych rundach
        int nextRound = match.Round + 1;

        // Szukamy meczu w następnej rundzie, który ma jeszcze wolne miejsce (Player2 == null)
        var nextMatch = bracket.Matches.FirstOrDefault(m => m.Round == nextRound && m.Player2Id == null);

        if (nextMatch == null)
        {
            // Jeśli nie ma meczu z wolnym miejscem, tworzymy nowy "oczekujący" mecz
            var newMatch = new Match
            {
                Round = nextRound,
                Player1 = winner,
                Player1Id = winnerId
            };
            bracket.Matches.Add(newMatch);
        }
        else
        {
            // Jeśli znaleźliśmy mecz, w którym ktoś już czeka, dopisujemy zwycięzcę jako Player2
            nextMatch.Player2 = winner;
            nextMatch.Player2Id = winnerId;
        }

        await context.SaveChangesAsync();
        return match;
    }
}

public class AuthPayload
{
    public string Token { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
}
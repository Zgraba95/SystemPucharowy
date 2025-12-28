using HotChocolate.Authorization;
using Microsoft.EntityFrameworkCore;
using TournamentAPI.Models;
using System.Security.Claims;

public class Query
{
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Tournament> GetTournaments([Service] AppDbContext context)
        => context.Tournaments;

    [Authorize] // pobieranie własnych meczów bez podawania ID
    [UseProjection]
    public IQueryable<Match> GetMyMatches([Service] AppDbContext context, ClaimsPrincipal claimsPrincipal)
    {
        var userId = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        return context.Matches.Where(m => m.Player1Id == userId || m.Player2Id == userId);
    }

    [UseProjection]
    [UseFiltering] 
    public IQueryable<Match> GetMatchesForRound(int round, [Service] AppDbContext context)
    {
        return context.Matches.Where(m => m.Round == round);
    }
}
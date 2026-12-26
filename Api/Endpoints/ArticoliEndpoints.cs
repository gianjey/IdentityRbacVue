using IdentityRbacVue.Data;
using IdentityRbacVue.Models;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacVue.Endpoints;

// Esempio di API protetta: ogni endpoint dichiara il privilegio che serve per chiamarlo.
// Con piu' nomi basta averne uno.
public static class ArticoliEndpoints
{
    public static void MapArticoli(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/articoli").RequireAuthorization();

        group.MapGet("/", async (string? sort, string? search, int? page, ApplicationDbContext db, IConfiguration configuration) =>
        {
            IQueryable<Articolo> articoli = db.Articoli.AsNoTracking();
            if (!string.IsNullOrEmpty(search))
            {
                articoli = articoli.Where(a => a.Titolo.Contains(search));
            }
            articoli = sort switch
            {
                "id_desc" => articoli.OrderByDescending(a => a.Id),
                "titolo_desc" => articoli.OrderByDescending(a => a.Titolo),
                "titolo" => articoli.OrderBy(a => a.Titolo),
                _ => articoli.OrderBy(a => a.Id)
            };
            return Results.Ok(await articoli.ToPagedAsync(page, configuration));
        }).RequireRoles("Admin", "Articolo_Read");

        group.MapGet("/{id:int}", async (int id, ApplicationDbContext db) =>
        {
            var articolo = await db.Articoli.FindAsync(id);
            return articolo == null ? Results.NotFound() : Results.Ok(articolo);
        }).RequireRoles("Admin", "Articolo_Read");

        group.MapPost("/", async (ArticoloRequest request, ApplicationDbContext db) =>
        {
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            var articolo = new Articolo { Titolo = request.Titolo, Testo = request.Testo };
            db.Articoli.Add(articolo);
            await db.SaveChangesAsync();
            return Results.Created("/api/articoli/" + articolo.Id, articolo);
        }).RequireRoles("Articolo_Create");

        group.MapPut("/{id:int}", async (int id, ArticoloRequest request, ApplicationDbContext db) =>
        {
            var articolo = await db.Articoli.FindAsync(id);
            if (articolo == null)
            {
                return Results.NotFound();
            }
            if (ApiHelpers.IsInvalid(request, out var problem))
            {
                return problem;
            }
            articolo.Titolo = request.Titolo;
            articolo.Testo = request.Testo;
            await db.SaveChangesAsync();
            return Results.Ok(articolo);
        }).RequireRoles("Articolo_Edit");

        group.MapDelete("/{id:int}", async (int id, ApplicationDbContext db) =>
        {
            var articolo = await db.Articoli.FindAsync(id);
            if (articolo == null)
            {
                return Results.NotFound();
            }
            db.Articoli.Remove(articolo);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireRoles("Articolo_Delete");
    }
}

using EmsiFind.Infrastructure;
using EmsiFind.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Data;

/// <summary>
/// Demo data for the presentation, Development only. Created exactly once: only if NONE of the
/// demo accounts exists yet (checked by email), whatever other data the database contains.
/// Everything is created in one transaction: all of it, or nothing.
/// Demo accounts are recognizable by their email: prenom.nom.demo@emsi-edu.ma.
/// </summary>
public static class DemoDataSeeder
{
    private sealed record DemoStudent(string Key, string FullName, string Filiere, string Email);

    private sealed record DemoItem(
        string Key, string OwnerKey, ItemType Type, string Title, string Description,
        string Category, string Location, int DaysAgo, ItemStatus Status,
        string? Question = null, string? Answer = null);

    private sealed record DemoClaim(
        string ItemKey, string ClaimantKey, string Message, string? Answer,
        ClaimStatus Status, int HoursAfterItem);

    public static readonly string[] DemoEmails =
    [
        "yassine.elamrani.demo@emsi-edu.ma",
        "salma.bennani.demo@emsi-edu.ma",
        "omar.tazi.demo@emsi-edu.ma",
        "imane.chraibi.demo@emsi-edu.ma"
    ];

    private static readonly DemoStudent[] Students =
    [
        new("yassine", "Yassine El Amrani", "4IIR", DemoEmails[0]),
        new("salma", "Salma Bennani", "3GC", DemoEmails[1]),
        new("omar", "Omar Tazi", "5IIR", DemoEmails[2]),
        new("imane", "Imane Chraibi", "4GESI", DemoEmails[3])
    ];

    // Every category and every location is used at least once. DaysAgo stays under 30 so the
    // auto-close rule does not close the demo items.
    private static readonly DemoItem[] Items =
    [
        // The exact demo case: Found, Cafétéria, Open, no claim yet.
        new("airpods", "salma", ItemType.Found, "Étui AirPods blanc",
            "Étui de charge AirPods blanc trouvé sur une table de la cafétéria vers midi. Il y a un autocollant dessus.",
            "Électronique", "Cafétéria", 2, ItemStatus.Open,
            "Quel autocollant est sur l'étui ?", "Barcelone"),
        new("airpods-lost", "omar", ItemType.Lost, "Boîtier AirPods perdu",
            "J'ai perdu le boîtier de mes AirPods (blanc, avec un autocollant) entre la cafétéria et la bibliothèque.",
            "Électronique", "Cafétéria", 3, ItemStatus.Open),
        new("carte", "yassine", ItemType.Found, "Carte étudiante EMSI",
            "Carte étudiante trouvée par terre près des casiers de la bibliothèque.",
            "Cartes et badges", "Bibliothèque", 9, ItemStatus.Returned,
            "Quelle filière est indiquée sur la carte ?", "5IIR"),
        new("cles-dacia", "imane", ItemType.Lost, "Clés de voiture Dacia",
            "Clés de voiture Dacia avec un porte-clés rouge en cuir. Perdues ce matin sur le parking.",
            "Clés", "Parking", 1, ItemStatus.ClaimPending),
        new("calculatrice", "omar", ItemType.Found, "Calculatrice Casio fx-991",
            "Calculatrice scientifique oubliée en salle B12 après l'examen de mathématiques.",
            "Électronique", "Salles de cours", 4, ItemStatus.ClaimPending,
            "Quel prénom est gravé au dos ?", "Imane"),
        new("veste", "salma", ItemType.Lost, "Veste en jean bleue",
            "Veste en jean bleu clair, taille M, oubliée sur un siège de l'amphithéâtre A.",
            "Vêtements", "Amphithéâtre", 6, ItemStatus.Open),
        new("sac", "imane", ItemType.Found, "Sac à dos noir Eastpak",
            "Sac à dos noir trouvé sur un banc de la cour, avec des cahiers à l'intérieur.",
            "Sacs", "Cour", 7, ItemStatus.Open,
            "Quelle marque de gourde est dans la poche avant ?", "Decathlon"),
        new("livre", "yassine", ItemType.Lost, "Livre « Introduction à l'algorithmique »",
            "Livre de Cormen (édition française), avec mon nom sur la première page. Perdu à la bibliothèque.",
            "Livres et cahiers", "Bibliothèque", 10, ItemStatus.Open),
        new("chargeur", "salma", ItemType.Found, "Chargeur MacBook USB-C",
            "Chargeur Apple USB-C 67 W resté branché au laboratoire d'informatique.",
            "Électronique", "Laboratoires", 12, ItemStatus.Returned,
            "De quelle couleur est l'autocollant sur le bloc ?", "Vert"),
        new("badge", "omar", ItemType.Lost, "Badge d'accès parking",
            "Badge blanc d'accès au parking, dans un porte-badge bleu.",
            "Cartes et badges", "Parking", 5, ItemStatus.Open),
        new("cahier", "yassine", ItemType.Found, "Cahier de TP de physique",
            "Cahier à spirale vert trouvé au laboratoire de physique.",
            "Livres et cahiers", "Laboratoires", 8, ItemStatus.Open,
            "Quel nom est écrit sur la première page ?", "Salma Bennani"),
        new("echarpe", "omar", ItemType.Found, "Écharpe grise en laine",
            "Écharpe grise oubliée sur une chaise de la cafétéria.",
            "Vêtements", "Cafétéria", 20, ItemStatus.Closed,
            "De quelle couleur sont les franges ?", "Noir"),
        new("usb", "imane", ItemType.Lost, "Clé USB SanDisk 32 Go",
            "Clé USB noire et rouge avec mon projet de fin d'année. Perdue en salle de cours.",
            "Électronique", "Salles de cours", 3, ItemStatus.Open),
        new("trousse", "salma", ItemType.Found, "Trousse bleue avec stylos",
            "Trousse bleue en tissu avec des stylos et un surligneur jaune, trouvée dans l'amphithéâtre B.",
            "Autre", "Amphithéâtre", 2, ItemStatus.Open,
            "Quelle marque sont les stylos ?", "Bic"),
        new("lunettes", "yassine", ItemType.Lost, "Lunettes de vue monture noire",
            "Lunettes de vue avec une monture noire rectangulaire, dans un étui marron.",
            "Autre", "Cour", 4, ItemStatus.Open),
        new("gourde", "imane", ItemType.Lost, "Gourde métallique verte",
            "Gourde verte de 750 ml avec des autocollants de voyage.",
            "Autre", "Autre", 6, ItemStatus.Open)
    ];

    // Claims consistent with the item statuses:
    // Returned items have one Accepted claim; ClaimPending items have Pending claims;
    // the Eastpak bag went back to Open after its only claim was rejected; the closed scarf's
    // pending claim was rejected when it was closed.
    private static readonly DemoClaim[] Claims =
    [
        new("carte", "omar", "C'est ma carte, je l'ai perdue mardi à la bibliothèque.", "5IIR", ClaimStatus.Accepted, 5),
        new("cles-dacia", "yassine", "Je les ai trouvées près de l'entrée du parking, je peux te les rendre à la pause.", null, ClaimStatus.Pending, 3),
        new("calculatrice", "imane", "C'est ma calculatrice, mon prénom est gravé au dos.", "imane", ClaimStatus.Pending, 6),
        new("calculatrice", "salma", "Je pense que c'est la mienne, je l'avais à l'examen.", "Salma", ClaimStatus.Pending, 9),
        new("sac", "yassine", "C'est mon sac, il y a mes cahiers de réseaux dedans.", "Nike", ClaimStatus.Rejected, 4),
        new("chargeur", "omar", "C'est mon chargeur, je l'ai oublié après le TP.", "vert", ClaimStatus.Accepted, 2),
        new("chargeur", "imane", "Il ressemble au mien.", "Blanc", ClaimStatus.Rejected, 4),
        new("echarpe", "salma", "Je crois que c'est mon écharpe.", "Gris", ClaimStatus.Rejected, 30)
    ];

    public static async Task SeedAsync(IServiceProvider provider, ILogger logger)
    {
        var db = provider.GetRequiredService<ApplicationDbContext>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var config = provider.GetRequiredService<IConfiguration>();

        // Exactly once: skip as soon as one demo account exists.
        var normalizedEmails = DemoEmails.Select(e => userManager.NormalizeEmail(e)).ToList();
        if (await db.Users.AnyAsync(u => normalizedEmails.Contains(u.NormalizedEmail!)))
        {
            logger.LogInformation("Demo data already present (demo accounts found): nothing to do.");
            return;
        }

        var password = config["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogError("Demo data NOT created: Seed:DemoPassword is missing. Set it with " +
                            "dotnet user-secrets set \"Seed:DemoPassword\" \"<password>\" --project EmsiFind");
            return;
        }

        // Check the password rules BEFORE writing anything.
        var passwordErrors = new List<IdentityError>();
        foreach (var validator in userManager.PasswordValidators)
        {
            var check = await validator.ValidateAsync(userManager, new ApplicationUser(), password);
            passwordErrors.AddRange(check.Errors);
        }
        if (passwordErrors.Count > 0)
        {
            logger.LogError("Demo data NOT created: Seed:DemoPassword breaks the password rules: {Errors}",
                string.Join(" | ", passwordErrors.Select(e => $"{e.Code}: {e.Description}")));
            return;
        }

        var categories = await db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);
        var locations = await db.Locations.ToDictionaryAsync(l => l.Name, l => l.Id);
        if (categories.Count == 0 || locations.Count == 0)
        {
            logger.LogError("Demo data NOT created: there are no categories or no locations.");
            return;
        }

        // All or nothing: UserManager uses the same DbContext, so it joins this transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var userIds = new Dictionary<string, string>();
        foreach (var student in Students)
        {
            var user = new ApplicationUser
            {
                UserName = student.Email,
                Email = student.Email,
                EmailConfirmed = true,
                FullName = student.FullName,
                Filiere = student.Filiere
            };
            var created = await userManager.CreateAsync(user, password);
            var inRole = created.Succeeded ? await userManager.AddToRoleAsync(user, AppRoles.Student) : created;
            if (!inRole.Succeeded)
            {
                logger.LogError("Demo data NOT created (rolled back): account {Email}: {Errors}", student.Email,
                    string.Join(" | ", inRole.Errors.Select(e => $"{e.Code}: {e.Description}")));
                return; // disposing the transaction without Commit rolls everything back
            }
            userIds[student.Key] = user.Id;
        }

        var now = DateTime.UtcNow;
        var items = new Dictionary<string, Item>();
        foreach (var demo in Items)
        {
            var createdAt = now.AddDays(-demo.DaysAgo).AddHours(-demo.Key.Length % 7); // spread the times
            items[demo.Key] = new Item
            {
                Title = demo.Title,
                Description = demo.Description,
                Type = demo.Type,
                Status = demo.Status,
                CategoryId = Resolve(categories, demo.Category),
                LocationId = Resolve(locations, demo.Location),
                // Lost/found the same day as the post, or the day before.
                DateOccurred = DateOnly.FromDateTime(AppDate.ToCampusTime(createdAt)).AddDays(-(demo.DaysAgo % 2)),
                VerificationQuestion = demo.Question,
                VerificationAnswer = demo.Answer,
                CreatedAt = createdAt,
                UserId = userIds[demo.OwnerKey]
            };
        }
        db.Items.AddRange(items.Values);

        foreach (var demo in Claims)
        {
            var item = items[demo.ItemKey];
            db.Claims.Add(new Claim
            {
                Item = item,
                ClaimantId = userIds[demo.ClaimantKey],
                Message = demo.Message,
                Answer = demo.Answer,
                Status = demo.Status,
                CreatedAt = item.CreatedAt.AddHours(demo.HoursAfterItem)
            });
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        logger.LogInformation("Demo data created: {Students} students, {Items} items, {Claims} claims.",
            Students.Length, Items.Length, Claims.Length);
    }

    /// <summary>
    /// Id of a category/location by name. If the admin renamed or deleted it, fall back to
    /// "Autre", or to any existing one.
    /// </summary>
    private static int Resolve(Dictionary<string, int> byName, string name) =>
        byName.TryGetValue(name, out var id) ? id
        : byName.TryGetValue("Autre", out var other) ? other
        : byName.Values.First();
}

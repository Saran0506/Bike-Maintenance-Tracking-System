using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace BikeMaintenance.Tests;

public class WorkflowIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public WorkflowIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, string UserId)> LoginAsAsync(string email, string password)
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        resp.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var token = doc.RootElement.GetProperty("token").GetString()!;
        var userId = doc.RootElement.GetProperty("user").GetProperty("id").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    [Fact]
    public async Task RoleMatrix_Enforces_AccessControl()
    {
        var (customer, _) = await LoginAsAsync("customer@bikemaintenance.local", "Customer@123");
        var (admin, _) = await LoginAsAsync("admin@bikemaintenance.local", "Admin@123");
        var (mechanic, _) = await LoginAsAsync("mechanic@bikemaintenance.local", "Mechanic@123");

        // Customer cannot access Admin /api/users
        var custUsers = await customer.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, custUsers.StatusCode);

        // Admin cannot create a bike
        var adminBike = await admin.PostAsJsonAsync("/api/bikes", new
        {
            bikeNumber = "KA00ADMIN1",
            brand = "Honda",
            model = "Activa",
            purchaseDate = DateTime.Today.AddMonths(-6)
        });
        Assert.Equal(HttpStatusCode.Forbidden, adminBike.StatusCode);

        // Mechanic cannot access Expense Report
        var mechExpense = await mechanic.GetAsync("/api/expenses");
        Assert.Equal(HttpStatusCode.Forbidden, mechExpense.StatusCode);
    }

    [Fact]
    public async Task BookingValidation_Rejects_PastDate_Sunday_And_Duplicates()
    {
        var (customer, _) = await LoginAsAsync("customer@bikemaintenance.local", "Customer@123");

        var bikesResp = await customer.GetFromJsonAsync<JsonElement[]>("/api/bikes", JsonOpts);
        Assert.NotNull(bikesResp);
        var bikeId = bikesResp![0].GetProperty("bikeId").GetInt32();

        // Past date rejected
        var pastResp = await customer.PostAsJsonAsync("/api/bookings", new
        {
            bikeId,
            bookingDate = DateTime.Today.AddDays(-2),
            serviceType = "Oil Change"
        });
        Assert.Equal(HttpStatusCode.BadRequest, pastResp.StatusCode);

        // Next Sunday rejected
        var nextSunday = DateTime.Today.AddDays(1);
        while (nextSunday.DayOfWeek != DayOfWeek.Sunday) nextSunday = nextSunday.AddDays(1);
        var sundayResp = await customer.PostAsJsonAsync("/api/bookings", new
        {
            bikeId,
            bookingDate = nextSunday,
            serviceType = "Oil Change"
        });
        Assert.Equal(HttpStatusCode.BadRequest, sundayResp.StatusCode);

        // Valid future non-Sunday date succeeds, duplicate on same date returns 409
        var validDate = nextSunday.AddDays(1);
        var first = await customer.PostAsJsonAsync("/api/bookings", new
        {
            bikeId,
            bookingDate = validDate,
            serviceType = "Chain Lubrication"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await customer.PostAsJsonAsync("/api/bookings", new
        {
            bikeId,
            bookingDate = validDate,
            serviceType = "Chain Lubrication"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task FullLifecycle_AdminReviewGate_And_ExpenseCalculation()
    {
        var (customer, _) = await LoginAsAsync("customer@bikemaintenance.local", "Customer@123");
        var (admin, _) = await LoginAsAsync("admin@bikemaintenance.local", "Admin@123");
        var (mechanic, mechId) = await LoginAsAsync("mechanic@bikemaintenance.local", "Mechanic@123");

        // Create a fresh bike for isolated expense math
        var bikeResp = await customer.PostAsJsonAsync("/api/bikes", new
        {
            bikeNumber = "KA05TEST99",
            brand = "Yamaha",
            model = "R15",
            purchaseDate = DateTime.Today.AddMonths(-3),
            insuranceExpiryDate = DateTime.Today.AddDays(10)
        });
        bikeResp.EnsureSuccessStatusCode();
        using var bikeDoc = JsonDocument.Parse(await bikeResp.Content.ReadAsStringAsync());
        var bikeId = bikeDoc.RootElement.GetProperty("bikeId").GetInt32();

        var slot = DateTime.Today.AddDays(5);
        if (slot.DayOfWeek == DayOfWeek.Sunday) slot = slot.AddDays(1);

        // 1. Customer requests booking
        var bookResp = await customer.PostAsJsonAsync("/api/bookings", new
        {
            bikeId,
            bookingDate = slot,
            serviceType = "Brake Service"
        });
        bookResp.EnsureSuccessStatusCode();
        using var bookDoc = JsonDocument.Parse(await bookResp.Content.ReadAsStringAsync());
        var bookingId = bookDoc.RootElement.GetProperty("bookingId").GetInt32();

        // 2. Admin approves & assigns mechanic
        var approveResp = await admin.PutAsJsonAsync("/api/bookings/status", new { bookingId, status = "Approved" });
        approveResp.EnsureSuccessStatusCode();

        var assignResp = await admin.PostAsJsonAsync("/api/assignments", new { bookingId, mechanicId = mechId });
        assignResp.EnsureSuccessStatusCode();

        // 3. Mechanic submits service record + spare part
        var srResp = await mechanic.PostAsJsonAsync("/api/service-records", new
        {
            bookingId,
            bikeId,
            serviceDate = DateTime.Today,
            laborCost = 400m,
            notes = "Front pads replaced",
            tasks = new[]
            {
                new { taskType = "BrakeService", description = "Brake bleed & pad fit", cost = 300m, isCompleted = true }
            }
        });
        srResp.EnsureSuccessStatusCode();
        using var srDoc = JsonDocument.Parse(await srResp.Content.ReadAsStringAsync());
        var srId = srDoc.RootElement.GetProperty("serviceRecordId").GetInt32();

        var partResp = await mechanic.PostAsJsonAsync("/api/spare-parts", new
        {
            serviceRecordId = srId,
            partType = "BrakePad",
            partName = "Brembo Pads",
            quantity = 2,
            unitCost = 250m
        });
        partResp.EnsureSuccessStatusCode();

        // Customer cannot see unreviewed record yet
        var custBefore = await customer.GetFromJsonAsync<JsonElement[]>($"/api/service-records?bikeId={bikeId}", JsonOpts);
        Assert.Empty(custBefore!);

        // 4. Admin reviews & shares
        var reviewResp = await admin.PostAsJsonAsync($"/api/service-records/{srId}/review", new { adminReviewNotes = "Verified" });
        reviewResp.EnsureSuccessStatusCode();

        // Customer now sees record and exact expense (ServiceCost: 400 + 300 = 700, PartsCost: 2 * 250 = 500, Total = 1200)
        var custAfter = await customer.GetFromJsonAsync<JsonElement[]>($"/api/service-records?bikeId={bikeId}", JsonOpts);
        Assert.Single(custAfter!);

        var summary = await customer.GetFromJsonAsync<JsonElement>($"/api/expenses/summary?bikeId={bikeId}", JsonOpts);
        Assert.Equal(700m, summary.GetProperty("totalServiceCost").GetDecimal());
        Assert.Equal(500m, summary.GetProperty("totalPartsCost").GetDecimal());
        Assert.Equal(1200m, summary.GetProperty("grandTotal").GetDecimal());
    }
}

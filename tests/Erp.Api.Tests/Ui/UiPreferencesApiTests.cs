using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp.Contracts.Security;
using Erp.Contracts.Ui;

namespace Erp.Api.Tests;

[Collection("API configuration")]
public sealed class UiPreferencesApiTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        using var client = await factory.CreateApiClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/ui/grid-views")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/ui/pins")).StatusCode);
    }

    [Fact]
    public async Task Grid_views_are_server_owned_persistent_and_ignore_client_user_id()
    {
        using var client = await factory.CreateApiClientAsync();
        var operatorToken = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        var viewerToken = await LoginAsync(client, ErpApiFactory.ViewerUserName, ErpApiFactory.ViewerPassword);

        // The request carries a forged userId (ignored by the additive contract); ownership must come from the token.
        using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/ui/grid-views"))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", operatorToken);
            request.Content = JsonContent.Create(new
            {
                userId = 9999,
                gridKey = "sales-order-list",
                name = "نمای API",
                hiddenColumns = new[] { "مشتری" },
                columnOrder = new[] { "شماره سفارش", "مشتری" },
                sortProperty = "OrderNumber",
                sortDescending = true,
                filters = new Dictionary<string, string> { ["orderNumber"] = "05268" }
            });
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var saved = await response.Content.ReadFromJsonAsync<UiGridViewDto>(Json);
            Assert.NotNull(saved);
            Assert.True(saved!.Id > 0);
            Assert.Equal("نمای API", saved.Name);
            Assert.Equal(["مشتری"], saved.HiddenColumns);
            Assert.Equal("05268", saved.Filters!["orderNumber"]);
        }

        Authorize(client, operatorToken);
        var own = await client.GetFromJsonAsync<List<UiGridViewDto>>("/api/ui/grid-views?gridKey=sales-order-list", Json);
        var mine = Assert.Single(own!);
        Assert.Equal("نمای API", mine.Name);

        // A fresh request (refresh/reload) still reads from the database.
        var reloaded = await client.GetFromJsonAsync<List<UiGridViewDto>>("/api/ui/grid-views?gridKey=sales-order-list", Json);
        Assert.Equal(mine.Id, Assert.Single(reloaded!).Id);

        Authorize(client, viewerToken);
        Assert.Empty((await client.GetFromJsonAsync<List<UiGridViewDto>>("/api/ui/grid-views", Json))!);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/ui/grid-views/{mine.Id}")).StatusCode);

        // Another authenticated (non-admin) user can persist own views independently.
        var viewerSaved = await client.PostAsJsonAsync("/api/ui/grid-views", new SaveUiGridViewRequest("other-grid", "نمای کاربر", null, null, null, false, null), Json);
        Assert.Equal(HttpStatusCode.OK, viewerSaved.StatusCode);
        var viewerView = await viewerSaved.Content.ReadFromJsonAsync<UiGridViewDto>(Json);
        Assert.NotEqual(mine.Id, viewerView!.Id);

        Authorize(client, operatorToken);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/ui/grid-views/{viewerView.Id}")).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<List<UiGridViewDto>>("/api/ui/grid-views?gridKey=sales-order-list", Json))!);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/ui/grid-views/{mine.Id}")).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<UiGridViewDto>>("/api/ui/grid-views?gridKey=sales-order-list", Json))!);
    }

    [Fact]
    public async Task Pins_are_owned_per_user_and_persist_until_unpinned()
    {
        using var client = await factory.CreateApiClientAsync();
        var operatorToken = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        var viewerToken = await LoginAsync(client, ErpApiFactory.ViewerUserName, ErpApiFactory.ViewerPassword);
        Authorize(client, operatorToken);

        var pinnedResponse = await client.PostAsJsonAsync("/api/ui/pins", new PinUiRecordRequest("sales-order", 4242, "سفارش ۰۵۲۶۸۰۴۲۴", "مشتری"), Json);
        Assert.Equal(HttpStatusCode.OK, pinnedResponse.StatusCode);
        var pinned = await pinnedResponse.Content.ReadFromJsonAsync<UiPinnedRecordDto>(Json);
        Assert.True(pinned!.Id > 0);
        Assert.Single((await client.GetFromJsonAsync<List<UiPinnedRecordDto>>("/api/ui/pins", Json))!);

        Authorize(client, viewerToken);
        Assert.Empty((await client.GetFromJsonAsync<List<UiPinnedRecordDto>>("/api/ui/pins", Json))!);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/ui/pins/{pinned.Id}")).StatusCode);

        Authorize(client, operatorToken);
        Assert.Single((await client.GetFromJsonAsync<List<UiPinnedRecordDto>>("/api/ui/pins", Json))!);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/ui/pins/{pinned.Id}")).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<UiPinnedRecordDto>>("/api/ui/pins", Json))!);
    }

    [Fact]
    public async Task Invalid_preference_payload_returns_persian_validation_error()
    {
        using var client = await factory.CreateApiClientAsync();
        var token = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        Authorize(client, token);
        var response = await client.PostAsJsonAsync("/api/ui/grid-views", new SaveUiGridViewRequest("", "", null, null, null, false, null), Json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("ui_preference_validation", body);
        Assert.Contains("معتبر", body);
    }

    private static async Task<string> LoginAsync(HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, password, "tests"), Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Json);
        return login!.AccessToken;
    }

    private static void Authorize(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
}

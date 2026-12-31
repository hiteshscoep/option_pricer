using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OptionPricer.Web.Tests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly object OneYearAtTheMoney = new
    {
        spot = 100, strike = 100, daysToExpiry = 365, ratePercent = 5, dividendYieldPercent = 2, volatilityPercent = 25,
    };

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(string path, object body)
    {
        var response = await _client.PostAsJsonAsync(path, body);
        return (response.StatusCode, await response.Content.ReadFromJsonAsync<JsonElement>());
    }

    [Fact]
    public async Task Price_returns_black_scholes_merton_price()
    {
        var (status, body) = await Post("/api/price", OneYearAtTheMoney);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(11.123761928058123, body.GetProperty("price").GetDouble(), 1e-9);
        Assert.Equal("Analytical", body.GetProperty("greeks").GetProperty("method").GetString());
    }

    [Fact]
    public async Task Empty_request_uses_friendly_defaults()
    {
        var (status, body) = await Post("/api/price", new { });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(body.GetProperty("price").GetDouble() > 0);
    }

    [Fact]
    public async Task Invalid_input_returns_validation_problem()
    {
        var (status, body) = await Post("/api/price", new { spot = -1 });
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.True(body.GetProperty("errors").TryGetProperty("Spot", out _));
    }

    [Fact]
    public async Task Unsupported_model_returns_problem_details()
    {
        var (status, body) = await Post("/api/price", new { style = "American", model = "BlackScholesMerton" });
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("European", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Summary_returns_formula_tree_and_convergence_for_european()
    {
        var (status, body) = await Post("/api/summary", OneYearAtTheMoney);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("Black-Scholes-Merton", body.GetProperty("formula").GetProperty("model").GetString());
        Assert.True(body.GetProperty("convergence").GetProperty("points").GetArrayLength() > 1);
    }

    [Fact]
    public async Task Summary_returns_only_the_tree_for_american()
    {
        var (status, body) = await Post("/api/summary", new { style = "American", right = "Put" });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("formula").ValueKind);
        Assert.True(body.GetProperty("tree").GetProperty("price").GetDouble() > 0);
    }

    [Fact]
    public async Task Implied_volatility_round_trips()
    {
        var (status, body) = await Post("/api/implied-volatility", new
        {
            spot = 100, strike = 100, daysToExpiry = 365, ratePercent = 5, dividendYieldPercent = 2, marketPrice = 11.123761928058123,
        });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(0.25, body.GetProperty("volatility").GetDouble(), 1e-8);
    }

    [Fact]
    public async Task Impossible_market_price_returns_unprocessable_entity()
    {
        var (status, _) = await Post("/api/implied-volatility", new { spot = 100, strike = 50, marketPrice = 0.0001 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
    }

    [Fact]
    public async Task Tree_returns_every_level()
    {
        var (status, body) = await Post("/api/tree", new { steps = 3, style = "American", right = "Put", model = "Binomial" });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(4, body.GetProperty("levels").GetArrayLength());
    }

    [Fact]
    public async Task Tree_too_large_to_draw_is_rejected()
    {
        var (status, _) = await Post("/api/tree", new { steps = 20 });
        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task Convergence_includes_points_and_reference()
    {
        var (status, body) = await Post("/api/convergence", new { steps = 100 });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(body.GetProperty("points").GetArrayLength() > 1);
        Assert.True(body.GetProperty("analyticalPrice").GetDouble() > 0);
    }

    [Fact]
    public async Task Visual_tree_returns_geometry_for_every_node_and_arrow()
    {
        var (status, body) = await Post("/api/visual/tree", new { steps = 4, style = "American", right = "Put" });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(15, body.GetProperty("nodes").GetArrayLength());
        Assert.Equal(20, body.GetProperty("edges").GetArrayLength());
        Assert.True(body.GetProperty("isAmerican").GetBoolean());
    }

    [Fact]
    public async Task Visual_tree_accepts_the_parameters_embedded_in_the_results_page()
    {
        var (status, _) = await Post("/api/visual/tree", new { Spot = "42", Strike = "40", DaysToExpiry = "182", Right = "Call", Style = "European", Steps = 5 });
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task Parameters_page_shows_only_the_form()
    {
        var html = await _client.GetStringAsync("/");
        Assert.Contains("Option parameters", html);
        Assert.DoesNotContain("class=\"price\"", html);
    }

    [Fact]
    public async Task Results_page_shows_black_scholes_tree_and_convergence_for_european()
    {
        var html = await _client.GetStringAsync("/Pricing/Results?Spot=42&Strike=40&DaysToExpiry=182&VolatilityPercent=20&RatePercent=10&Steps=200");
        Assert.Contains("<h2>Black-Scholes</h2>", html);
        Assert.Contains("Binomial tree", html);
        Assert.Contains("Convergence", html);
        Assert.Contains("id=\"tree-host\"", html);
        Assert.Contains("tree.js", html);
    }

    [Fact]
    public async Task Results_page_shows_only_the_tree_for_american()
    {
        var html = await _client.GetStringAsync("/Pricing/Results?Style=American&Right=Put&Steps=200");
        Assert.Contains("Binomial tree", html);
        Assert.DoesNotContain("Convergence", html);
    }

    [Fact]
    public async Task Invalid_parameters_return_to_the_form_with_an_error()
    {
        var html = await _client.GetStringAsync("/Pricing/Results?Spot=-5");
        Assert.Contains("Option parameters", html);
        Assert.Contains("must be between", html);
    }
}

using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using OWJIFY.Application.Common;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Domain.Enums;
using Xunit;

namespace OWJIFY.IntegrationTests;

public class AuthEndpointsIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AuthEndpointsIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_Customer_Returns_Success_And_AuthResponse()
    {
        var request = new RegisterRequest
        {
            FullName = "New Customer Test",
            Email = "newcustomer@test.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = UserRole.Customer
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(_jsonOptions);
        content.Should().NotBeNull();
        content!.Success.Should().BeTrue();
        content.Data.Should().NotBeNull();
        content.Data!.Email.Should().Be("newcustomer@test.com");
        content.Data.Role.Should().Be("Customer");
        content.Data.AccessToken.Should().NotBeNullOrEmpty();
        content.Data.RefreshToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_With_Seed_Customer_Succeeds()
    {
        var request = new LoginRequest
        {
            Email = "customer@owjify.com",
            Password = "Customer123!"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(_jsonOptions);
        content!.Success.Should().BeTrue();
        content.Data!.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_With_Invalid_Password_Fails()
    {
        var request = new LoginRequest
        {
            Email = "customer@owjify.com",
            Password = "WrongPassword999!"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var content = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(_jsonOptions);
        content!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Categories_Endpoint_Returns_Seeded_Categories()
    {
        var response = await _client.GetAsync("/api/v1/categories");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Web & Mobile Development");
    }

    [Fact]
    public async Task Customer_Cannot_Access_Admin_Users_Endpoint()
    {
        // 1. Login as customer
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "customer@owjify.com",
            Password = "Customer123!"
        });
        var authData = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(_jsonOptions);
        var token = authData!.Data!.AccessToken;

        // 2. Attempt to access Admin users endpoint
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_Can_Access_Admin_Users_Endpoint()
    {
        // 1. Login as Admin
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "admin@owjify.com",
            Password = "Admin123!"
        });
        var authData = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(_jsonOptions);
        var token = authData!.Data!.AccessToken;

        // 2. Access Admin users endpoint
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/users");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

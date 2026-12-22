using System.Net;
using System.Net.Http.Json;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Users.RegisterUser;
using Evently.Modules.Users.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Users.IntegrationTests.Users;

public class RegisterUserTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    public static readonly TheoryData<string, string, string, string> InvalidRequests = new()
    {
        { "", Faker.Internet.Password(), Faker.Name.FirstName(), Faker.Name.LastName() },
        { Faker.Internet.Email(), "", Faker.Name.FirstName(), Faker.Name.LastName() },
        { Faker.Internet.Email(), "12345", Faker.Name.FirstName(), Faker.Name.LastName() },
        { Faker.Internet.Email(), "Abcdef12!", Faker.Name.FirstName(), Faker.Name.LastName() },
        { Faker.Internet.Email(), "Aa1!aaaaaa", Faker.Name.FirstName(), new string('x', 101) },
        { Faker.Internet.Email(), "Aa1!" + new string('a', 125), Faker.Name.FirstName(), Faker.Name.LastName() },
        { new string('a', 250) + "@test.com", "Aa1!aaaaaa", Faker.Name.FirstName(), Faker.Name.LastName() },
        { Faker.Internet.Email(), Faker.Internet.Password(), "", Faker.Name.LastName() },
        { Faker.Internet.Email(), Faker.Internet.Password(), Faker.Name.FirstName(), "" }
    };
    
    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Should_ReturnBadRequest_WhenRequestIsInvalid(string email, string password, string firstName, string lastName)
    {
        // Act
        HttpResponseMessage response = await HttpClient
            .PostAsJsonAsync("users/register",
                new
                {
                    Email = email,
                    Password = password,
                    FirstName = firstName,
                    LastName = lastName
                });
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Should_ReturnOk_WhenRequestIsValid()
    {
        // Arrange
        var request = new
        {
            Email = "create@test.com",
            Password = NewValidPassword(),
            FirstName = Faker.Name.FirstName(),
            LastName = Faker.Name.LastName()
        };
        
        // Act
        HttpResponseMessage response = await HttpClient .PostAsJsonAsync("users/register", request);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_ReturnAccessToken_WhenUserIsRegistered()
    {
        // Arrange
        var request = new
        {
            Email = "token@test.com",
            Password = NewValidPassword(),
            FirstName = Faker.Name.FirstName(),
            LastName = Faker.Name.LastName()
        };
        
        // Act
        HttpResponseMessage response = await HttpClient .PostAsJsonAsync("users/register", request);
        string accessToken = await GetAccessTokenAsync(request.Email, request.Password);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        accessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Seeder_ShouldEnrollAKnownAuthenticator_WhenAnOtpSecretIsGiven()
    {
        // Arrange: the development seeder's way of creating the AI agent accounts.
        string email = $"agent-{Guid.NewGuid():N}@test.com";
        string realmBaseUrl = KeycloakBaseAddress();

        // Act
        Result<Guid> withOtp = await Sender.Send(new RegisterUserCommand(
            email, NewValidPassword(), "AI", "Agent", EmailVerified: true, OtpSecret: "Abcdefghij0123456789"));
        string plainEmail = $"plain-{Guid.NewGuid():N}@test.com";
        Result<Guid> withoutOtp = await Sender.Send(new RegisterUserCommand(plainEmail, NewValidPassword(), "Plain", "User"));

        // Assert
        withOtp.IsSuccess.Should().BeTrue();
        withoutOtp.IsSuccess.Should().BeTrue();
        (await KeycloakTestRealm.GetCredentialTypesAsync(realmBaseUrl, email)).Should().Contain(["password", "otp"]);
        (await KeycloakTestRealm.GetCredentialTypesAsync(realmBaseUrl, plainEmail)).Should().Equal("password");
    }
}

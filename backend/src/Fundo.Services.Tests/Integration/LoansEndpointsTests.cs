using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace Fundo.Services.Tests.Integration
{
    public class LoansEndpointsTests : IClassFixture<CustomWebApplicationFactory>
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public LoansEndpointsTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });

            // Force the deterministic seed data to be present before exercising endpoints.
            _ = _factory.ActiveLoanId;
        }

        private sealed record LoanResponseDto(Guid Id, string ApplicantName, decimal Amount, decimal CurrentBalance, string Status);

        private sealed record PagedResultDto(LoanResponseDto[] Items, int Page, int PageSize, int TotalCount);

        private sealed record ProblemDto(int Status, string Title, string[] Errors);

        [Fact]
        public async Task CreateLoan_ReturnsCreatedWithBody()
        {
            var response = await _client.PostAsJsonAsync("/loans", new { applicantName = "New Applicant", amount = 1234.56m });

            response.StatusCode.Should().Be(HttpStatusCode.Created);

            var body = await response.Content.ReadFromJsonAsync<LoanResponseDto>(JsonOptions);
            body!.ApplicantName.Should().Be("New Applicant");
            body.Amount.Should().Be(1234.56m);
            body.CurrentBalance.Should().Be(1234.56m);
            body.Status.Should().Be("Active");
            body.Id.Should().NotBeEmpty();
        }

        [Fact]
        public async Task ListLoans_ReturnsPagedResult()
        {
            var response = await _client.GetAsync("/loans?page=1&pageSize=10");

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<PagedResultDto>(JsonOptions);
            body!.Page.Should().Be(1);
            body.PageSize.Should().Be(10);
            body.TotalCount.Should().BeGreaterThanOrEqualTo(2);
            body.Items.Should().NotBeEmpty();
        }

        [Fact]
        public async Task GetLoanById_WhenExists_ReturnsLoan()
        {
            var response = await _client.GetAsync($"/loans/{_factory.ActiveLoanId}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<LoanResponseDto>(JsonOptions);
            body!.Id.Should().Be(_factory.ActiveLoanId);
            body.Status.Should().Be("Active");
        }

        [Fact]
        public async Task GetLoanById_WhenMissing_ReturnsNotFoundWithProblem()
        {
            var response = await _client.GetAsync($"/loans/{Guid.NewGuid()}");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

            var problem = await response.Content.ReadFromJsonAsync<ProblemDto>(JsonOptions);
            problem!.Status.Should().Be(404);
            problem.Errors.Should().NotBeEmpty();
        }

        [Fact]
        public async Task MakePayment_HappyPath_UpdatesBalanceAndStatus()
        {
            // Create a fresh loan so this test is independent of shared seed state.
            var created = await _client.PostAsJsonAsync("/loans", new { applicantName = "Payer", amount = 200m });
            var loan = await created.Content.ReadFromJsonAsync<LoanResponseDto>(JsonOptions);

            var response = await _client.PostAsJsonAsync($"/loans/{loan!.Id}/payment", new { amount = 200m });

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var body = await response.Content.ReadFromJsonAsync<LoanResponseDto>(JsonOptions);
            body!.CurrentBalance.Should().Be(0m);
            body.Status.Should().Be("Paid");
        }

        [Fact]
        public async Task MakePayment_ExceedingBalance_ReturnsConflictWithProblem()
        {
            var created = await _client.PostAsJsonAsync("/loans", new { applicantName = "Overpayer", amount = 100m });
            var loan = await created.Content.ReadFromJsonAsync<LoanResponseDto>(JsonOptions);

            var response = await _client.PostAsJsonAsync($"/loans/{loan!.Id}/payment", new { amount = 5000m });

            response.StatusCode.Should().Be(HttpStatusCode.Conflict);

            var problem = await response.Content.ReadFromJsonAsync<ProblemDto>(JsonOptions);
            problem!.Status.Should().Be(409);
            problem.Errors.Should().Contain("Payment exceeds the current balance.");
        }

        [Fact]
        public async Task CreateLoan_WithEmptyName_ReturnsValidationProblem()
        {
            var response = await _client.PostAsJsonAsync("/loans", new { applicantName = "", amount = 100m });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var problem = await response.Content.ReadFromJsonAsync<ProblemDto>(JsonOptions);
            problem!.Status.Should().Be(400);
            problem.Errors.Should().NotBeEmpty();
        }

        [Fact]
        public async Task HealthStub_RemainsAnonymousAndReturnsOk()
        {
            var response = await _client.GetAsync("/loan");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}

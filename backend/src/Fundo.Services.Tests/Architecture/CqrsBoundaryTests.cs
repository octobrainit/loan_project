using FluentAssertions;
using Fundo.Abstractions.Cqrs;
using Fundo.Applications.WebApi.Features.Loans.GetLoanById;
using Fundo.Applications.WebApi.Infrastructure.Persistence;
using NetArchTest.Rules;
using Xunit;

namespace Fundo.Services.Tests.Architecture
{
    public class CqrsBoundaryTests
    {
        [Fact]
        public void QueryHandlers_ShouldNotDependOnWriteDbContext()
        {
            var result = Types.InAssembly(typeof(GetLoanByIdHandler).Assembly)
                .That()
                .ImplementInterface(typeof(IQueryHandler<,>))
                .ShouldNot()
                .HaveDependencyOn(typeof(IWriteDbContext).FullName)
                .GetResult();

            result.IsSuccessful.Should().BeTrue(
                "query handlers must depend on IReadDbContext only");
        }
    }
}

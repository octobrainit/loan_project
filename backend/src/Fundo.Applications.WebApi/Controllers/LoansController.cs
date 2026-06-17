using System;
using System.Threading;
using System.Threading.Tasks;
using Fundo.Abstractions.Messaging;
using Fundo.Applications.WebApi.Domain.Loans;
using Fundo.Applications.WebApi.Features.Loans.CreateLoan;
using Fundo.Applications.WebApi.Features.Loans.GetLoanById;
using Fundo.Applications.WebApi.Features.Loans.ListLoans;
using Fundo.Applications.WebApi.Features.Loans.MakePayment;
using Fundo.Applications.WebApi.Features.Loans.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Fundo.Applications.WebApi.Controllers
{
    /// <summary>
    /// Loan management endpoints. Each action maps the HTTP request onto a command or query
    /// and delegates execution to the mediator.
    /// </summary>
    [ApiController]
    [Route("loans")]
    [Authorize]
    [Produces("application/json")]
    public sealed class LoansController : ControllerBase
    {
        private readonly ISender _sender;

        public LoansController(ISender sender)
        {
            _sender = sender;
        }

        [HttpPost]
        [ProducesResponseType(typeof(LoanResponse), StatusCodes.Status201Created)]
        public async Task<ActionResult<LoanResponse>> Create(
            [FromBody] CreateLoanRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CreateLoanCommand(request.ApplicantName, request.Amount);
            var response = await _sender.Send(command, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(LoanResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<LoanResponse>> GetById(Guid id, CancellationToken cancellationToken)
        {
            var response = await _sender.Send(new GetLoanByIdQuery(id), cancellationToken);
            return Ok(response);
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<LoanListItem>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<LoanListItem>>> List(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] string? sortDir = null,
            [FromQuery] LoanStatus? status = null,
            CancellationToken cancellationToken = default)
        {
            var query = new ListLoansQuery(page, pageSize, sortBy, sortDir, status);
            var response = await _sender.Send(query, cancellationToken);
            return Ok(response);
        }

        [HttpPost("{id:guid}/payment")]
        [ProducesResponseType(typeof(LoanResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<LoanResponse>> MakePayment(
            Guid id,
            [FromBody] MakePaymentRequest request,
            CancellationToken cancellationToken)
        {
            var command = new MakePaymentCommand(id, request.Amount);
            var response = await _sender.Send(command, cancellationToken);
            return Ok(response);
        }
    }
}

import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';

import { environment } from '../../../../environments/environment';
import { Loan, PagedResult } from '../models/loan.model';
import { LoanService } from './loan.service';

describe('LoanService', () => {
  const baseUrl = `${environment.apiUrl}/loans`;

  let service: LoanService;
  let httpMock: HttpTestingController;

  const sampleLoan: Loan = {
    id: 'loan-1',
    applicantName: 'John Doe',
    amount: 25000,
    currentBalance: 18750,
    status: 'Active',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [LoanService, provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(LoanService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('builds the list query with paging, sorting and status filter', () => {
    const paged: PagedResult<Loan> = {
      items: [sampleLoan],
      page: 1,
      pageSize: 10,
      totalCount: 1,
    };

    service
      .getLoans({ page: 1, pageSize: 10, sortBy: 'applicantName', sortDir: 'asc', status: 'Active' })
      .subscribe((result) => expect(result).toEqual(paged));

    const request = httpMock.expectOne(
      (req) =>
        req.url === baseUrl &&
        req.params.get('page') === '1' &&
        req.params.get('pageSize') === '10' &&
        req.params.get('sortBy') === 'applicantName' &&
        req.params.get('sortDir') === 'asc' &&
        req.params.get('status') === 'Active',
    );
    expect(request.request.method).toBe('GET');
    request.flush(paged);
  });

  it('omits optional query parameters when not provided', () => {
    service.getLoans({ page: 2, pageSize: 25 }).subscribe();

    const request = httpMock.expectOne(
      (req) => req.url === baseUrl && req.params.get('page') === '2',
    );
    expect(request.request.params.has('sortBy')).toBeFalse();
    expect(request.request.params.has('status')).toBeFalse();
    request.flush({ items: [], page: 2, pageSize: 25, totalCount: 0 });
  });

  it('posts the create-loan body to /loans', () => {
    service.createLoan({ applicantName: 'Jane Smith', amount: 5000 }).subscribe();

    const request = httpMock.expectOne(baseUrl);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ applicantName: 'Jane Smith', amount: 5000 });
    request.flush(sampleLoan);
  });

  it('posts a payment to /loans/{id}/payment', () => {
    service.makePayment('loan-1', { amount: 250 }).subscribe();

    const request = httpMock.expectOne(`${baseUrl}/loan-1/payment`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ amount: 250 });
    request.flush(sampleLoan);
  });

  it('fetches a single loan by id', () => {
    service.getLoan('loan-1').subscribe((loan) => expect(loan).toEqual(sampleLoan));

    const request = httpMock.expectOne(`${baseUrl}/loan-1`);
    expect(request.request.method).toBe('GET');
    request.flush(sampleLoan);
  });
});

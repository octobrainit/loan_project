import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../../../environments/environment';
import {
  CreateLoanRequest,
  ListLoansParams,
  Loan,
  PagedResult,
  PaymentRequest,
} from '../models/loan.model';

/**
 * Data-access service for the loans API. Each method maps one-to-one to a
 * backend endpoint and returns cold observables consumed via the async pipe.
 */
@Injectable({ providedIn: 'root' })
export class LoanService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/loans`;

  /** `GET /loans` with server-side paging, sorting, and optional status filter. */
  getLoans(params: ListLoansParams): Observable<PagedResult<Loan>> {
    let httpParams = new HttpParams()
      .set('page', params.page)
      .set('pageSize', params.pageSize);

    if (params.sortBy) {
      httpParams = httpParams.set('sortBy', params.sortBy);
    }
    if (params.sortDir) {
      httpParams = httpParams.set('sortDir', params.sortDir);
    }
    if (params.status) {
      httpParams = httpParams.set('status', params.status);
    }

    return this.http.get<PagedResult<Loan>>(this.baseUrl, { params: httpParams });
  }

  /** `GET /loans/{id}`. */
  getLoan(id: string): Observable<Loan> {
    return this.http.get<Loan>(`${this.baseUrl}/${id}`);
  }

  /** `POST /loans`. */
  createLoan(request: CreateLoanRequest): Observable<Loan> {
    return this.http.post<Loan>(this.baseUrl, request);
  }

  /** `POST /loans/{id}/payment`. */
  makePayment(id: string, request: PaymentRequest): Observable<Loan> {
    return this.http.post<Loan>(`${this.baseUrl}/${id}/payment`, request);
  }
}

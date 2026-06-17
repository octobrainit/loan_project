/** Loan lifecycle status as represented by the backend (string enum). */
export type LoanStatus = 'Active' | 'Paid';

/** A loan as returned by the API (`LoanResponse`). */
export interface Loan {
  readonly id: string;
  readonly applicantName: string;
  readonly amount: number;
  readonly currentBalance: number;
  readonly status: LoanStatus;
}

/** Generic server-side paged result envelope. */
export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

/** Body for `POST /loans`. */
export interface CreateLoanRequest {
  readonly applicantName: string;
  readonly amount: number;
}

/** Body for `POST /loans/{id}/payment`. */
export interface PaymentRequest {
  readonly amount: number;
}

/** Sortable columns accepted by the list endpoint. */
export type LoanSortField = 'applicantName' | 'amount' | 'currentBalance' | 'status' | 'id';

/** Sort direction accepted by the list endpoint. */
export type SortDirection = 'asc' | 'desc';

/** Query parameters for `GET /loans`. */
export interface ListLoansParams {
  readonly page: number;
  readonly pageSize: number;
  readonly sortBy?: LoanSortField;
  readonly sortDir?: SortDirection;
  readonly status?: LoanStatus;
}

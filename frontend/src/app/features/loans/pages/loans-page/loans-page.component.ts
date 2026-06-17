import { ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule, MatButtonToggleChange } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Sort, MatSortModule } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { filter, finalize, forkJoin } from 'rxjs';

import { AuthService } from '../../../../core/auth/auth.service';
import { PageHeaderComponent } from '../../../../shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';
import {
  ListLoansParams,
  Loan,
  LoanSortField,
  LoanStatus,
  SortDirection,
} from '../../models/loan.model';
import { LoanService } from '../../services/loan.service';
import { LoanCreateDialogComponent } from '../../components/loan-create-dialog/loan-create-dialog.component';
import {
  LoanPaymentDialogComponent,
  LoanPaymentDialogData,
} from '../../components/loan-payment-dialog/loan-payment-dialog.component';

const DEFAULT_PAGE_SIZE = 10;
const PAGE_SIZE_OPTIONS: readonly number[] = [5, 10, 25, 50];
const SORTABLE_FIELDS: readonly LoanSortField[] = [
  'applicantName',
  'amount',
  'currentBalance',
  'status',
  'id',
];

interface LoansQuery {
  pageIndex: number;
  pageSize: number;
  sortBy?: LoanSortField;
  sortDir?: SortDirection;
  status?: LoanStatus;
}

/** Accurate dashboard counts, derived from the list endpoint's `totalCount`. */
interface LoanStats {
  readonly total: number;
  readonly active: number;
  readonly paid: number;
}

/** Descriptor for a single summary stat card in the dashboard header. */
interface StatCard {
  readonly key: 'total' | 'active' | 'paid';
  readonly label: string;
  readonly icon: string;
  readonly tone: 'primary' | 'warning' | 'success';
}

const STAT_CARDS: readonly StatCard[] = [
  { key: 'total', label: 'Total loans', icon: 'account_balance_wallet', tone: 'primary' },
  { key: 'active', label: 'Active', icon: 'pending_actions', tone: 'warning' },
  { key: 'paid', label: 'Paid', icon: 'task_alt', tone: 'success' },
];

/**
 * Smart component for the loans dashboard. Owns the query state (paging,
 * sorting, status filter), loads data from the API on every change, and
 * orchestrates the create / payment dialogs.
 */
@Component({
  selector: 'app-loans-page',
  standalone: true,
  imports: [
    CurrencyPipe,
    MatButtonModule,
    MatButtonToggleModule,
    MatCardModule,
    MatDialogModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressSpinnerModule,
    MatSortModule,
    MatTableModule,
    MatToolbarModule,
    MatTooltipModule,
    PageHeaderComponent,
    StatusBadgeComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './loans-page.component.html',
  styleUrl: './loans-page.component.scss',
})
export class LoansPageComponent implements OnInit {
  private readonly loanService = inject(LoanService);
  private readonly dialog = inject(MatDialog);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly displayedColumns: readonly string[] = [
    'applicantName',
    'amount',
    'currentBalance',
    'status',
    'actions',
  ];
  protected readonly pageSizeOptions = PAGE_SIZE_OPTIONS;

  protected readonly statCards = STAT_CARDS;

  protected readonly loans = signal<readonly Loan[]>([]);
  protected readonly totalCount = signal<number>(0);
  protected readonly loading = signal<boolean>(false);
  protected readonly statusFilter = signal<LoanStatus | ''>('');
  protected readonly stats = signal<LoanStats | null>(null);

  protected readonly userName = this.authService.userName;

  private readonly query = signal<LoansQuery>({
    pageIndex: 0,
    pageSize: DEFAULT_PAGE_SIZE,
  });

  ngOnInit(): void {
    this.loadLoans();
    this.loadStats();
  }

  protected get pageIndex(): number {
    return this.query().pageIndex;
  }

  protected get pageSize(): number {
    return this.query().pageSize;
  }

  protected onPageChange(event: PageEvent): void {
    this.query.update((current) => ({
      ...current,
      pageIndex: event.pageIndex,
      pageSize: event.pageSize,
    }));
    this.loadLoans();
  }

  protected onSortChange(sort: Sort): void {
    const sortBy = this.toSortField(sort.active);
    const sortDir: SortDirection | undefined =
      sort.direction === '' ? undefined : (sort.direction as SortDirection);

    this.query.update((current) => ({
      ...current,
      pageIndex: 0,
      sortBy: sortDir ? sortBy : undefined,
      sortDir,
    }));
    this.loadLoans();
  }

  protected onStatusFilterChange(change: MatButtonToggleChange): void {
    const value = (change.value as LoanStatus | '') ?? '';
    this.statusFilter.set(value);
    this.query.update((current) => ({
      ...current,
      pageIndex: 0,
      status: value === '' ? undefined : value,
    }));
    this.loadLoans();
  }

  protected openCreateDialog(): void {
    this.dialog
      .open<LoanCreateDialogComponent, undefined, Loan>(LoanCreateDialogComponent, {
        width: '420px',
        autoFocus: false,
      })
      .afterClosed()
      .pipe(
        filter((created): created is Loan => created !== undefined),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.refresh());
  }

  protected openPaymentDialog(loan: Loan): void {
    this.dialog
      .open<LoanPaymentDialogComponent, LoanPaymentDialogData, Loan>(LoanPaymentDialogComponent, {
        width: '420px',
        autoFocus: false,
        data: { loan },
      })
      .afterClosed()
      .pipe(
        filter((updated): updated is Loan => updated !== undefined),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.refresh());
  }

  protected logout(): void {
    this.authService.logout();
  }

  protected trackByLoanId(_index: number, loan: Loan): string {
    return loan.id;
  }

  private refresh(): void {
    this.loadLoans();
    this.loadStats();
  }

  private loadLoans(): void {
    this.loading.set(true);
    this.loanService
      .getLoans(this.toListParams(this.query()))
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loans.set(result.items);
        this.totalCount.set(result.totalCount);
      });
  }

  /**
   * Derives accurate dashboard counts from the existing list endpoint without
   * any backend change: three minimal `pageSize=1` calls whose `totalCount`
   * gives the exact totals for all / Active / Paid loans.
   */
  private loadStats(): void {
    const countParams = (status?: LoanStatus): ListLoansParams => ({
      page: 1,
      pageSize: 1,
      status,
    });

    forkJoin({
      total: this.loanService.getLoans(countParams()),
      active: this.loanService.getLoans(countParams('Active')),
      paid: this.loanService.getLoans(countParams('Paid')),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        this.stats.set({
          total: result.total.totalCount,
          active: result.active.totalCount,
          paid: result.paid.totalCount,
        });
      });
  }

  protected statValue(card: StatCard): number {
    const current = this.stats();
    return current ? current[card.key] : 0;
  }

  private toListParams(query: LoansQuery): ListLoansParams {
    return {
      page: query.pageIndex + 1,
      pageSize: query.pageSize,
      sortBy: query.sortBy,
      sortDir: query.sortDir,
      status: query.status,
    };
  }

  private toSortField(active: string): LoanSortField {
    return SORTABLE_FIELDS.includes(active as LoanSortField)
      ? (active as LoanSortField)
      : 'id';
  }
}

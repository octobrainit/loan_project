import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { LoanStatus } from '../../../features/loans/models/loan.model';

/**
 * Presentational coloured chip communicating a loan's status. Rendered as a
 * rounded pill with a tinted background and a leading status dot
 * (Active = amber, Paid = green). Reusable across any view that needs to render
 * an `Active` / `Paid` state consistently.
 */
@Component({
  selector: 'app-status-badge',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span
      class="status-badge"
      [class.status-badge--active]="status() === 'Active'"
      [class.status-badge--paid]="status() === 'Paid'"
    >
      <span class="status-badge__dot" aria-hidden="true"></span>
      <span class="status-badge__label">{{ label() }}</span>
    </span>
  `,
  styleUrl: './status-badge.component.scss',
})
export class StatusBadgeComponent {
  /** Loan status to render. */
  readonly status = input.required<LoanStatus>();

  protected readonly label = computed<string>(() => this.status());
}

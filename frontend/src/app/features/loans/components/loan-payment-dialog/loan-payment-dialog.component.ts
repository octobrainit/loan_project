import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import {
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { CurrencyPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';

import { extractApiErrorMessages } from '../../../../core/http/api-error-messages';
import { Loan } from '../../models/loan.model';
import { LoanService } from '../../services/loan.service';

interface PaymentForm {
  amount: FormControl<number | null>;
}

/** Data passed into the payment dialog: the loan a payment is applied to. */
export interface LoanPaymentDialogData {
  readonly loan: Loan;
}

/**
 * Dialog hosting a typed reactive form to record a payment against a loan. The
 * current balance is shown as a hint. Server-side failures (e.g. a 409 when the
 * payment exceeds the balance) are surfaced inline and the dialog stays open;
 * it closes only on success, returning the updated {@link Loan} so the caller
 * can refresh the list.
 */
@Component({
  selector: 'app-loan-payment-dialog',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    CurrencyPipe,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './loan-payment-dialog.component.html',
  styleUrl: './loan-payment-dialog.component.scss',
})
export class LoanPaymentDialogComponent {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly loanService = inject(LoanService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly dialogRef =
    inject<MatDialogRef<LoanPaymentDialogComponent, Loan>>(MatDialogRef);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly data = inject<LoanPaymentDialogData>(MAT_DIALOG_DATA);
  protected readonly submitting = signal<boolean>(false);
  protected readonly serverErrors = signal<readonly string[]>([]);

  protected readonly form: FormGroup<PaymentForm> = this.formBuilder.group<PaymentForm>({
    amount: this.formBuilder.control<number | null>(null, {
      validators: [Validators.required, Validators.min(0.01)],
    }),
  });

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const { amount } = this.form.getRawValue();
    if (amount === null) {
      return;
    }

    this.serverErrors.set([]);
    this.submitting.set(true);
    this.loanService
      .makePayment(this.data.loan.id, { amount })
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (loan: Loan) => {
          this.snackBar.open('Payment registered successfully.', 'Dismiss', {
            duration: 4000,
            verticalPosition: 'top',
            panelClass: ['app-snackbar', 'app-success-snackbar'],
          });
          this.dialogRef.close(loan);
        },
        error: (error: HttpErrorResponse) => {
          this.serverErrors.set(extractApiErrorMessages(error));
        },
      });
  }

  protected cancel(): void {
    this.dialogRef.close();
  }
}

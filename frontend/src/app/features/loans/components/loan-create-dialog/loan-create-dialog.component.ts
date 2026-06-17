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
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs';

import { extractApiErrorMessages } from '../../../../core/http/api-error-messages';
import { Loan } from '../../models/loan.model';
import { LoanService } from '../../services/loan.service';

interface CreateLoanForm {
  applicantName: FormControl<string>;
  amount: FormControl<number | null>;
}

/**
 * Dialog hosting a typed reactive form to register a new loan. Server-side
 * failures are surfaced inline and the dialog stays open; it closes only on
 * success, returning the created {@link Loan} so the caller can refresh the list.
 */
@Component({
  selector: 'app-loan-create-dialog',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './loan-create-dialog.component.html',
  styleUrl: './loan-create-dialog.component.scss',
})
export class LoanCreateDialogComponent {
  private readonly formBuilder = inject(NonNullableFormBuilder);
  private readonly loanService = inject(LoanService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly dialogRef = inject<MatDialogRef<LoanCreateDialogComponent, Loan>>(MatDialogRef);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly submitting = signal<boolean>(false);
  protected readonly serverErrors = signal<readonly string[]>([]);

  protected readonly form: FormGroup<CreateLoanForm> = this.formBuilder.group<CreateLoanForm>({
    applicantName: this.formBuilder.control('', {
      validators: [Validators.required, Validators.maxLength(200)],
    }),
    amount: this.formBuilder.control<number | null>(null, {
      validators: [Validators.required, Validators.min(0.01)],
    }),
  });

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const { applicantName, amount } = this.form.getRawValue();
    if (amount === null) {
      return;
    }

    this.serverErrors.set([]);
    this.submitting.set(true);
    this.loanService
      .createLoan({ applicantName: applicantName.trim(), amount })
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (loan: Loan) => {
          this.snackBar.open('Loan created successfully.', 'Dismiss', {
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

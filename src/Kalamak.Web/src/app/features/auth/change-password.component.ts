import { Component, inject } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ApiService } from '../../core/services/api.service';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule],
  template: `
    <main class="page">
      <mat-card class="form-card">
        <mat-card-title>تغيير كلمة المرور</mat-card-title>
        <mat-card-content [formGroup]="form">
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>كلمة المرور الحالية</mat-label>
            <input matInput type="password" formControlName="currentPassword">
          </mat-form-field>
          <mat-form-field appearance="outline" class="full-width">
            <mat-label>كلمة المرور الجديدة</mat-label>
            <input matInput type="password" formControlName="newPassword">
          </mat-form-field>
          <p class="error" *ngIf="errorMessage">{{ errorMessage }}</p>
          <p class="success" *ngIf="successMessage">{{ successMessage }}</p>
          <button mat-flat-button color="primary" [disabled]="form.invalid || saving" (click)="submit()">
            حفظ كلمة المرور
          </button>
        </mat-card-content>
      </mat-card>
    </main>
  `,
  styles: [`.form-card{max-width:520px;margin:auto}.form-card mat-card-content{display:grid;padding-top:18px}.error{color:#dc2626}.success{color:#15803d}`]
})
export class ChangePasswordComponent {
  private readonly api = inject(ApiService);
  private readonly fb = inject(FormBuilder);
  form = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(10)]]
  });
  saving = false;
  errorMessage = '';
  successMessage = '';

  submit() {
    if (this.form.invalid) return;
    this.saving = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.api.post<void>('/auth/change-password', this.form.getRawValue()).subscribe({
      next: () => {
        this.form.reset();
        this.successMessage = 'تم تغيير كلمة المرور بنجاح.';
        this.saving = false;
      },
      error: () => {
        this.errorMessage = 'تعذر تغيير كلمة المرور. تحقق من كلمة المرور الحالية ومتطلبات الكلمة الجديدة.';
        this.saving = false;
      }
    });
  }
}

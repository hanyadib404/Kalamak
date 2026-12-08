import { Component, inject } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { AuthService } from '../../core/services/auth.service';
import { CommonModule } from '@angular/common';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <main class="auth-page">
      <mat-card>
        <div class="auth-brand">
          <img src="center-logo-256.png" alt="شعار مركز الأنبا توماس السائح" width="112" height="112">
          <h1>تسجيل الدخول إلى كلامك</h1>
        </div>
        <mat-card-content [formGroup]="form">
          <mat-form-field appearance="outline" class="full-width"><mat-label>البريد الإلكتروني</mat-label><input matInput formControlName="email" /></mat-form-field>
          <mat-form-field appearance="outline" class="full-width"><mat-label>كلمة المرور</mat-label><input matInput type="password" formControlName="password" /></mat-form-field>
          <p class="error" *ngIf="error">{{ error }}</p>
          <button mat-flat-button color="primary" class="full-width" [disabled]="form.invalid || loading" (click)="submit()">دخول</button>
          <p class="muted">لإنشاء حساب جديد، يُرجى التواصل مع إدارة مركز الأنبا توماس.</p>
        </mat-card-content>
      </mat-card>
    </main>
  `,
  styles: [`.auth-page{min-height:100vh;display:grid;place-items:center;padding:24px}.auth-page mat-card{width:min(420px,100%);padding:18px}.error{color:#dc2626}.auth-brand{display:flex;flex-direction:column;align-items:center;gap:12px;margin:4px 0 20px;text-align:center}.auth-brand img{width:112px;height:112px;border-radius:50%;object-fit:cover}.auth-brand h1{margin:0;font-size:1.3rem}`]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });
  loading = false;
  error = '';

  submit() {
    if (this.form.invalid) return;
    this.loading = true;
    this.auth.login(this.form.controls.email.value, this.form.controls.password.value).subscribe({
      next: () => this.auth.getCurrentUser().subscribe({
        next: user => void this.router.navigate([
          user.roles.includes('CenterAdmin') ? '/center-admin' :
            user.roles.includes('PlatformAdmin') ? '/admin' : '/app/feed'
        ]),
        error: () => {
          this.error = 'تعذر تحميل بيانات الحساب. حاول تسجيل الدخول مجددًا.';
          this.loading = false;
        }
      }),
      error: () => { this.error = 'بيانات الدخول غير صحيحة'; this.loading = false; }
    });
  }
}

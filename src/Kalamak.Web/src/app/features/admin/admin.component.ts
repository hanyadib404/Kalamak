import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ApiService } from '../../core/services/api.service';

@Component({
  standalone: true,
  imports: [CommonModule, MatCardModule, MatProgressSpinnerModule],
  template: `
    <div class="page">
      <header class="admin-header">
        <img src="center-logo-512.jpg" alt="شعار مركز الأنبا توماس السائح" width="512" height="512">
        <div>
          <h1>لوحة إدارة المنصة</h1>
          <p class="muted">مركز الأنبا توماس السائح للرعاية النهارية</p>
        </div>
      </header>
      <mat-spinner *ngIf="loading"></mat-spinner>
      <div class="card-grid" *ngIf="dashboard">
        <mat-card><mat-card-title>{{ dashboard.centerCount }}</mat-card-title><mat-card-content>المركز</mat-card-content></mat-card>
        <mat-card><mat-card-title>{{ dashboard.pendingCenterCount }}</mat-card-title><mat-card-content>حالة موافقة المركز</mat-card-content></mat-card>
        <mat-card><mat-card-title>{{ dashboard.parentCount }}</mat-card-title><mat-card-content>أولياء الأمور</mat-card-content></mat-card>
        <mat-card><mat-card-title>{{ dashboard.specialistCount }}</mat-card-title><mat-card-content>الأخصائيون</mat-card-content></mat-card>
        <mat-card><mat-card-title>{{ dashboard.appointmentCount }}</mat-card-title><mat-card-content>المواعيد</mat-card-content></mat-card>
        <mat-card><mat-card-title>{{ dashboard.openReportCount }}</mat-card-title><mat-card-content>البلاغات المفتوحة</mat-card-content></mat-card>
      </div>
      <h2>قائمة البلاغات</h2>
      <div class="card-grid">
        <mat-card *ngFor="let post of reports">
          <mat-card-title>{{ post.reportCount }} بلاغًا</mat-card-title>
          <mat-card-content>{{ post.text }}</mat-card-content>
        </mat-card>
        <p *ngIf="reports.length === 0" class="muted">لا توجد بلاغات مفتوحة.</p>
      </div>
    </div>
  `,
  styles: [`
    .admin-header{display:flex;align-items:center;gap:18px;margin:0 0 24px;padding:18px 20px;border:1px solid #e4e6eb;border-radius:14px;
      background:linear-gradient(135deg,#fff 55%,#fdf2f3);box-shadow:0 1px 3px #00000012}
    .admin-header img{width:88px;height:88px;flex:0 0 88px;border-radius:50%;object-fit:cover;background:#fff;box-shadow:0 6px 18px rgba(125,38,55,.18)}
    .admin-header h1{margin:0 0 4px;font-size:1.5rem}
    .admin-header p{margin:0}
    @media(max-width:520px){.admin-header{flex-direction:column;text-align:center;gap:12px}.admin-header img{width:76px;height:76px;flex-basis:auto}}
  `]
})
export class AdminComponent implements OnInit {
  private readonly api = inject(ApiService);
  dashboard: any;
  reports: any[] = [];
  loading = true;

  ngOnInit(): void {
    this.api.get<any>('/admin/dashboard').subscribe({
      next: value => { this.dashboard = value; this.loading = false; },
      error: () => this.loading = false
    });
    this.api.get<any[]>('/admin/moderation').subscribe({
      next: value => this.reports = value,
      error: () => this.reports = []
    });
  }
}

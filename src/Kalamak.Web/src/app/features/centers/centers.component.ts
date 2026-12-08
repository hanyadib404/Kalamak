import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { ApiService } from '../../core/services/api.service';

interface Center {
  id: string;
  nameAr: string;
  nameEn: string;
  address: string | null;
}

@Component({
  standalone: true,
  imports: [RouterLink, MatCardModule, MatProgressSpinnerModule],
  template: `
    <div class="page">
      <header class="center-header">
        <a routerLink="/" aria-label="العودة إلى الصفحة الرئيسية">
          <img src="center-logo-512.jpg" alt="شعار مركز الأنبا توماس السائح" width="512" height="512">
        </a>
        <div>
          <h1>مركز الأنبا توماس السائح</h1>
          <p class="muted">لخدمة ذوي الاحتياجات الخاصة</p>
        </div>
      </header>

      @if (loading()) {
        <mat-spinner diameter="40"></mat-spinner>
      } @else {
        <div class="card-grid">
          @for (center of items(); track center.id) {
            <mat-card>
              <mat-card-title>{{ center.nameAr }}</mat-card-title>
              <mat-card-subtitle>{{ center.nameEn }}</mat-card-subtitle>
              <mat-card-content>{{ center.address || 'عنوان غير متاح' }}</mat-card-content>
            </mat-card>
          } @empty {
            <p class="muted">بيانات المركز غير متاحة حاليًا.</p>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .center-header{display:flex;align-items:center;gap:20px;margin:0 0 24px;padding:20px 22px;border:1px solid #e4e6eb;border-radius:14px;
      background:linear-gradient(135deg,#fff 55%,#fdf2f3);box-shadow:0 1px 3px #00000012}
    .center-header a{flex:none;border-radius:50%}
    .center-header img{display:block;width:112px;height:112px;border-radius:50%;object-fit:cover;background:#fff;box-shadow:0 6px 18px rgba(125,38,55,.18)}
    .center-header h1{margin:0 0 6px;font-size:1.6rem}
    .center-header p{margin:0}
    mat-card{padding:16px}
    @media(max-width:520px){.center-header{flex-direction:column;text-align:center;gap:12px}.center-header img{width:92px;height:92px}.center-header h1{font-size:1.3rem}}
  `]
})
export class CentersComponent implements OnInit {
  private readonly api = inject(ApiService);
  // Signals: the app runs without zone.js, so plain fields set in an HTTP callback never re-render.
  readonly loading = signal(false);
  readonly items = signal<Center[]>([]);

  ngOnInit() { this.load(); }

  load() {
    this.loading.set(true);
    this.api.get<{ items: Center[] }>('/centers', { page: 1, pageSize: 1 }).subscribe({
      next: r => { this.items.set(r.items); this.loading.set(false); },
      error: () => this.loading.set(false)
    });
  }
}

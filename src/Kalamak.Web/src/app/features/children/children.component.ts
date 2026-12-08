import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';

interface Child {
  id: string;
  fullName: string;
  dateOfBirth: string;
}

@Component({
  standalone: true,
  imports: [CommonModule, MatCardModule, RouterLink],
  template: `
    <div class="page">
      <h1>أطفالي</h1>
      <p class="muted">لإضافة طفل أو تحديث بياناته، يُرجى التواصل مع إدارة مركز الأنبا توماس.</p>
      <p *ngIf="loading()" class="muted">جارٍ تحميل بيانات الأطفال...</p>
      <p *ngIf="loadError()" class="error" role="alert">
        {{ loadError() }}
        <button type="button" (click)="load()">إعادة المحاولة</button>
      </p>
      <div class="card-grid">
        <mat-card *ngFor="let child of children()">
          <mat-card-title>{{ child.fullName }}</mat-card-title>
          <mat-card-subtitle>{{ child.dateOfBirth }}</mat-card-subtitle>
          <mat-card-actions>
            <a class="progress-link" routerLink="/app/progress" [queryParams]="{ child: child.id }">التقييمات والتقارير</a>
          </mat-card-actions>
        </mat-card>
        <p *ngIf="!loading() && !loadError() && children().length === 0" class="muted">
          لا توجد بيانات أطفال مرتبطة بحسابك بعد.
        </p>
      </div>
    </div>`,
  styles: [`.progress-link{display:inline-block;margin-top:8px;font-weight:600;color:var(--primary);text-decoration:none}.progress-link:hover{text-decoration:underline}`]
})
export class ChildrenComponent implements OnInit {
  private readonly api = inject(ApiService);
  children = signal<Child[]>([]);
  loading = signal(false);
  loadError = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.get<Child[]>('/children').subscribe({
      next: children => {
        this.children.set(children);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set('تعذر تحميل بيانات الأطفال. تحقق من اتصالك ثم أعد المحاولة.');
        this.loading.set(false);
      }
    });
  }
}

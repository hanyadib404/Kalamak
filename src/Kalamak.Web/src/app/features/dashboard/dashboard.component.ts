import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';

@Component({
  standalone:true,
  imports:[RouterLink, MatCardModule, MatButtonModule],
  template:`<div class="page"><h1>مرحبًا بك في كلامك</h1><p class="muted">تابع رحلة طفلك ومواعيده من مكان واحد.</p>
    <div class="card-grid">
      <mat-card><mat-card-title>أطفالي</mat-card-title><mat-card-content>عرض ملفات الأطفال المسجلين عن طريق المركز.</mat-card-content><mat-card-actions><a mat-button routerLink="/app/children">فتح</a></mat-card-actions></mat-card>
      <mat-card><mat-card-title>المواعيد</mat-card-title><mat-card-content>تابع المواعيد التي يحددها مركز الأنبا توماس.</mat-card-content><mat-card-actions><a mat-button routerLink="/app/appointments">فتح</a></mat-card-actions></mat-card>
      <mat-card><mat-card-title>مجتمع الآباء</mat-card-title><mat-card-content>شارك تجربة ودعم بين العائلات.</mat-card-content><mat-card-actions><a mat-button routerLink="/app/feed">فتح</a></mat-card-actions></mat-card>
      <mat-card><mat-card-title>مركز الأنبا توماس</mat-card-title><mat-card-content>تعرّف على خدمات المركز وأخصائييه.</mat-card-content><mat-card-actions><a mat-button routerLink="/centers">عرض المركز</a></mat-card-actions></mat-card>
    </div></div>`
})
export class DashboardComponent {}

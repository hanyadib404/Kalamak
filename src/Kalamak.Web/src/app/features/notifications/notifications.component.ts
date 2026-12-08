import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { ApiService } from '../../core/services/api.service';

@Component({
  standalone:true,
  imports:[CommonModule,MatCardModule,MatButtonModule],
  template:`<div class="page"><h1>الإشعارات</h1>
    <button mat-stroked-button (click)="readAll()">تحديد الكل كمقروء</button>
    <div class="feed"><mat-card *ngFor="let item of items" [class.unread]="!item.isRead"><mat-card-title>{{item.title}}</mat-card-title><mat-card-content>{{item.body}}</mat-card-content><mat-card-actions><button mat-button *ngIf="!item.isRead" (click)="read(item.id)">تحديد كمقروء</button></mat-card-actions></mat-card></div></div>`,
  styles:[`.feed{display:grid;gap:12px;margin-top:16px}.unread{border-inline-start:4px solid var(--primary)}`]
})
export class NotificationsComponent implements OnInit {
  private readonly api=inject(ApiService);
  items:any[]=[];
  ngOnInit(){this.load();}
  load(){this.api.get<any[]>('/notifications',{page:1,pageSize:20}).subscribe(r=>this.items=r);}
  read(id:string){this.api.post<any>(`/notifications/${id}/read`,{}).subscribe(()=>this.load());}
  readAll(){this.api.post<any>('/notifications/read-all',{}).subscribe(()=>this.load());}
}

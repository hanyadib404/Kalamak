import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';

interface FeedPost {
  id: string;
  text: string;
  createdAt: string;
  whatsAppNumber: string | null;
  likeCount: number;
  commentCount: number;
  media: Array<{ url: string }>;
}

@Component({
  standalone: true,
  imports: [CommonModule, MatCardModule, RouterLink],
  template: `
    <main class="page">
      <header class="center-header">
        <img src="center-logo-512.jpg" alt="شعار مركز الأنبا توماس السائح" width="512" height="512">
        <div class="center-header-text">
          <h1>مركز الأنبا توماس السائح للرعاية النهارية</h1>
          <p>لخدمة ذوي الاحتياجات الخاصة · منشورات وأخبار المركز</p>
        </div>
      </header>
      <aside *ngIf="!auth.signedIn()" class="guest-cta">
        <p>هل أنت ولي أمر في المركز؟ سجّل الدخول لمتابعة مواعيد طفلك وتقييماته وتقارير جلساته.</p>
        <a routerLink="/login">تسجيل الدخول</a>
      </aside>
      <p *ngIf="loading()" class="state">جارٍ تحميل المنشورات...</p>
      <p *ngIf="feedError()" class="error" role="alert">{{ feedError() }}</p>
      <p *ngIf="!loading() && !feedError() && posts().length === 0" class="state">
        لا توجد منشورات حاليًا.
      </p>

      <section class="feed" aria-label="منشورات المركز">
        <mat-card *ngFor="let post of posts()" class="post-card">
          <header class="post-header">
            <img class="center-avatar" src="center-logo-256.png" alt="" aria-hidden="true">
            <div class="author-details">
              <strong>مركز الأنبا توماس السائح للرعاية النهارية</strong>
              <div class="post-meta">
                <time [attr.datetime]="post.createdAt">{{ post.createdAt | date:'mediumDate' }}</time>
                <span aria-hidden="true">·</span>
                <span>منشور المركز</span>
              </div>
            </div>
            <span class="more" aria-hidden="true">•••</span>
          </header>

          <mat-card-content class="post-content">
            <p class="post-text">{{ post.text }}</p>
            <img *ngFor="let image of post.media" [src]="image.url" alt="صورة المنشور">
          </mat-card-content>

          <div *ngIf="post.whatsAppNumber" class="contact-strip">
            <a class="whatsapp-button"
               [href]="whatsappUrl(post.whatsAppNumber, post.text)"
               target="_blank"
               rel="noopener noreferrer"
               aria-label="أرسل استفسارًا عن المنشور عبر واتساب">
              <span class="whatsapp-icon" aria-hidden="true">☎</span>
              <span>WhatsApp</span>
            </a>
            <div class="contact-copy">
              <strong>للاستفسار عن خدمات المركز</strong>
              <span>تواصل معنا مباشرة</span>
            </div>
          </div>

          <footer class="post-actions">
            <button *ngIf="auth.hasRole('Parent')" type="button" class="action-button" (click)="like(post.id)">
              <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 10v11H4V10h3Zm3 11h7.2a2 2 0 0 0 1.9-1.4l2-6A2 2 0 0 0 19.2 11H15l.7-3.4A2.2 2.2 0 0 0 13.5 5L10 10v11Z"/></svg>
              <span>إعجاب</span><b>{{ post.likeCount }}</b>
            </button>
            <span class="action-stat">
              <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20 11.5a7.5 7.5 0 0 1-7.5 7.5 8 8 0 0 1-3.4-.8L4 20l1.2-4A7.4 7.4 0 0 1 5 12a7.5 7.5 0 1 1 15-.5Z"/></svg>
              {{ post.commentCount }}
            </span>
            <span class="action-stat share-label">
              <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14 5 20 11 14 17M20 11H9a5 5 0 0 0-5 5v3"/></svg>
              مشاركة
            </span>
          </footer>
        </mat-card>
      </section>
    </main>`,
  styles: [`
    .page{max-width:760px;margin:0 auto;padding:20px 14px;direction:rtl}
    .center-header{display:flex;align-items:center;gap:18px;margin:0 0 20px;padding:18px 20px;border:1px solid #e4e6eb;border-radius:14px;
      background:linear-gradient(135deg,#fff 55%,#fdf2f3);box-shadow:0 1px 3px #00000012}
    .center-header img{width:96px;height:96px;flex:0 0 96px;border-radius:50%;object-fit:cover;background:#fff;box-shadow:0 6px 18px rgba(125,38,55,.18)}
    .center-header-text{min-width:0}
    .center-header h1{font-size:1.4rem;line-height:1.4;margin:0 0 6px}
    .center-header p{margin:0;color:#65676b;font-size:.95rem}
    @media(max-width:520px){.center-header{flex-direction:column;text-align:center;gap:12px}.center-header img{width:84px;height:84px;flex-basis:auto}.center-header h1{font-size:1.2rem}}
    .feed{display:grid;gap:18px}
    .guest-cta{display:flex;align-items:center;justify-content:space-between;gap:14px;margin:0 0 20px;padding:14px 18px;border-radius:12px;background:#eef2ff;border:1px solid #c7d2fe}
    .guest-cta p{margin:0;color:#312e81;line-height:1.6}
    .guest-cta a{flex:none;padding:9px 18px;border-radius:10px;background:var(--primary);color:#fff;text-decoration:none;font-weight:700}
    .guest-cta a:hover{background:var(--primary-dark)}
    @media(max-width:520px){.guest-cta{flex-direction:column;align-items:stretch;text-align:center}}
    .post-card{overflow:hidden;border:1px solid #e4e6eb;border-radius:10px;background:#fff;box-shadow:0 1px 3px #00000012}
    .post-header{display:flex;align-items:center;gap:12px;padding:14px 16px}
    .center-avatar{width:48px;height:48px;flex:0 0 48px;display:block;border-radius:50%;object-fit:cover;background:#fff;border:1px solid #e5e7eb}
    .author-details{min-width:0;display:grid;gap:5px}
    .author-details strong{font-size:.98rem;line-height:1.4}
    .post-meta{display:flex;align-items:center;gap:6px;color:#65676b;font-size:.82rem}
    .more{margin-inline-start:auto;color:#65676b;letter-spacing:2px;font-weight:800}
    .post-content{padding:0!important}
    .post-text{margin:0;padding:4px 16px 14px;color:#0866ff;font-size:1.13rem;font-weight:650;line-height:1.7;white-space:pre-line}
    .post-content img{display:block;width:100%;max-height:650px;object-fit:contain;background:#f0eee8}
    .contact-strip{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:14px 16px;background:#f7f8fa;border-bottom:1px solid #e4e6eb}
    .contact-copy{display:grid;gap:4px;color:#65676b;font-size:.9rem}
    .contact-copy strong{color:#34363a}
    .whatsapp-button{display:inline-flex;align-items:center;justify-content:center;gap:8px;min-height:44px;padding:8px 16px;border-radius:10px;background:#e4e6eb;color:#1c1e21;text-decoration:none;font-size:1rem;font-weight:650;white-space:nowrap}
    .whatsapp-icon{display:inline-grid;width:24px;height:24px;place-items:center;border-radius:50%;background:#25a75a;color:#fff;font-family:Arial,sans-serif;font-size:16px;line-height:1}
    .post-actions{display:flex;align-items:center;justify-content:space-around;min-height:52px;padding:4px 10px;color:#65676b}
    .action-button,.action-stat{display:inline-flex;align-items:center;justify-content:center;gap:7px;min-height:40px;padding:6px 10px;color:inherit;font:inherit}
    .action-button{border:0;background:transparent;cursor:pointer}
    .action-button:hover{background:#f2f3f5;border-radius:6px}
    .action-button svg,.action-stat svg{width:21px;height:21px;fill:none;stroke:currentColor;stroke-width:1.8;stroke-linecap:round;stroke-linejoin:round}
    .action-button b{font-weight:500}
    .state{color:#65676b}
    .error{color:#b42318}
    @media(max-width:480px){.page{padding:14px 8px}.post-header{padding:12px}.contact-strip{padding:12px}.contact-copy{font-size:.8rem}.whatsapp-button{padding:7px 11px}}
  `]
})
export class FeedComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly auth = inject(AuthService);
  readonly posts = signal<FeedPost[]>([]);
  readonly loading = signal(true);
  readonly feedError = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.feedError.set('');
    this.api.get<FeedPost[]>('/feed', { page: 1, pageSize: 20 }).subscribe({
      next: posts => {
        this.posts.set(posts);
        this.loading.set(false);
      },
      error: () => {
        this.feedError.set('تعذر تحميل المنشورات.');
        this.loading.set(false);
      }
    });
  }

  like(id: string): void {
    this.api.post<unknown>(`/posts/${id}/like`, {}).subscribe({
      next: () => this.load(),
      error: () => this.feedError.set('تعذر تسجيل الإعجاب.')
    });
  }

  whatsappUrl(number: string, postText: string): string {
    const message = `مرحبًا، أود الاستفسار عن هذا المنشور: ${postText}`;
    return `https://wa.me/${number.replace(/\D/g, '')}?text=${encodeURIComponent(message)}`;
  }
}

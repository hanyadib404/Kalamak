import { Component, DestroyRef, HostListener, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../core/services/auth.service';
import { RealtimeNotificationsService } from '../core/services/realtime-notifications.service';

type Role = 'Parent' | 'Specialist' | 'Receptionist' | 'CenterAdmin' | 'PlatformAdmin';

interface NavLink {
  path: string;
  label: string;
  /** 'all' = any signed-in user; 'guest' = visitors who are not signed in; 'everyone' = both. */
  roles: Role[] | 'all' | 'guest' | 'everyone';
}

/* Each link lists the roles whose API calls back the page behind it:
 * - /appointments/my returns a parent's or specialist's own appointments, and the whole center's for center staff;
 * - /children (list) is ParentOnly;
 * - notifications and change-password are open to any signed-in user. */
const LINKS: NavLink[] = [
  { path: '/center-admin', label: 'إدارة المركز', roles: ['CenterAdmin'] },
  { path: '/admin', label: 'لوحة المنصة', roles: ['PlatformAdmin'] },
  { path: '/app/feed', label: 'الرئيسية', roles: 'everyone' },
  { path: '/centers', label: 'مركزنا وأخصائيونا', roles: 'guest' },
  { path: '/app/children', label: 'أطفالي', roles: ['Parent'] },
  { path: '/app/appointments', label: 'المواعيد', roles: ['Parent', 'Specialist', 'CenterAdmin'] },
  { path: '/app/progress', label: 'التقييمات والتقارير', roles: ['Parent', 'Specialist'] },
  { path: '/app/notifications', label: 'الإشعارات', roles: 'all' },
  { path: '/app/security', label: 'تغيير كلمة المرور', roles: 'all' }
];

const ROLE_LABELS: Record<Role, string> = {
  Parent: 'ولي أمر',
  Specialist: 'أخصائي',
  Receptionist: 'استقبال',
  CenterAdmin: 'مدير المركز',
  PlatformAdmin: 'مدير المنصة'
};

/** Shared shell for visitors and every role: a top bar on wide screens, a collapsible menu on narrow ones. */
@Component({
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header class="topbar">
      <div class="bar">
        <a class="brand" routerLink="/app/feed" aria-label="كلامك — مركز الأنبا توماس، الصفحة الرئيسية">
          <img src="center-logo-256.png" alt="" width="44" height="44">
        </a>

        <nav id="main-nav" class="nav" [class.open]="menuOpen()" aria-label="القائمة الرئيسية">
          @for (link of links(); track link.path) {
            <a [routerLink]="link.path" routerLinkActive="active" ariaCurrentWhenActive="page">{{ link.label }}</a>
          }
          <div class="nav-user">
            @if (auth.signedIn()) {
              @if (user(); as u) {
                <span class="who">{{ u.fullName }}<small>{{ roleLabel() }}</small></span>
              }
              <button type="button" class="logout" (click)="logout()">خروج</button>
            } @else {
              <a class="login" routerLink="/login">تسجيل الدخول</a>
            }
          </div>
        </nav>

        <button
          type="button" class="menu-toggle"
          [attr.aria-expanded]="menuOpen()" aria-controls="main-nav"
          [attr.aria-label]="menuOpen() ? 'إغلاق القائمة' : 'فتح القائمة'"
          (click)="menuOpen.set(!menuOpen())">
          <svg viewBox="0 0 24 24" width="24" height="24" aria-hidden="true">
            @if (menuOpen()) {
              <path d="M6 6l12 12M18 6L6 18" />
            } @else {
              <path d="M4 7h16M4 12h16M4 17h16" />
            }
          </svg>
        </button>
      </div>
    </header>
    @if (menuOpen()) {
      <div class="backdrop" (click)="menuOpen.set(false)"></div>
    }
    <main><router-outlet /></main>
  `,
  styles: [`
    :host { display: block; }
    .topbar {
      position: sticky; top: 0; z-index: 100;
      background: var(--primary); color: #fff;
      box-shadow: 0 2px 8px rgba(15, 23, 42, .18);
    }
    .bar {
      max-width: 1180px; margin-inline: auto;
      display: flex; align-items: center; gap: 16px;
      min-height: 60px; padding-inline: 16px;
    }
    .brand { display: flex; align-items: center; flex: none; border-radius: 50%; }
    /* White disc: the logo's red reads poorly straight on the blue bar. */
    .brand img { display: block; width: 44px; height: 44px; border-radius: 50%; background: #fff; padding: 2px; box-shadow: 0 1px 4px rgba(15, 23, 42, .25); }

    .nav { display: flex; align-items: center; gap: 4px; flex: 1; min-width: 0; }
    .nav > a {
      color: #fff; text-decoration: none; white-space: nowrap;
      padding: 8px 12px; border-radius: 8px; font-size: .95rem;
      transition: background-color .15s;
    }
    .nav > a:hover { background: rgba(255, 255, 255, .1); }
    .nav > a.active { background: rgba(255, 255, 255, .2); font-weight: 600; }
    .nav a:focus-visible, .logout:focus-visible, .menu-toggle:focus-visible, .brand:focus-visible {
      outline: 2px solid #fff; outline-offset: 2px;
    }

    .nav-user { margin-inline-start: auto; display: flex; align-items: center; gap: 12px; }
    .who { display: flex; flex-direction: column; line-height: 1.2; font-size: .9rem; text-align: end; }
    .who small { opacity: .8; font-size: .75rem; }
    .logout {
      font: inherit; color: #fff; cursor: pointer;
      background: transparent; border: 1px solid rgba(255, 255, 255, .5);
      border-radius: 8px; padding: 6px 14px;
    }
    .logout:hover { background: rgba(255, 255, 255, .12); }
    .nav-user .login {
      color: var(--primary); background: #fff; text-decoration: none; font-weight: 700;
      border-radius: 8px; padding: 7px 16px; white-space: nowrap;
    }
    .nav-user .login:hover { background: #eef2ff; }
    .login:focus-visible { outline: 2px solid #fff; outline-offset: 2px; }

    .menu-toggle {
      display: none; margin-inline-start: auto;
      background: transparent; border: 0; color: #fff; cursor: pointer;
      width: 44px; height: 44px; border-radius: 8px; align-items: center; justify-content: center;
    }
    .menu-toggle:hover { background: rgba(255, 255, 255, .12); }
    .menu-toggle svg { fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; }
    .backdrop { display: none; }

    /* Narrow screens: the links collapse into a panel under the bar. */
    @media (max-width: 960px) {
      .menu-toggle { display: inline-flex; }
      .nav {
        display: none;
        position: absolute; inset-inline: 0; top: 100%;
        flex-direction: column; align-items: stretch; gap: 2px;
        padding: 8px 12px 14px;
        background: var(--primary-dark);
        box-shadow: 0 8px 16px rgba(15, 23, 42, .25);
        max-height: calc(100dvh - 60px); overflow-y: auto;
      }
      .nav.open { display: flex; }
      .nav > a { padding: 12px; font-size: 1rem; }
      .nav-user {
        margin: 8px 0 0; padding-top: 12px;
        border-top: 1px solid rgba(255, 255, 255, .2);
        justify-content: space-between;
      }
      .who { text-align: start; }
      .backdrop {
        display: block; position: fixed; inset: 0; z-index: 99;
        background: rgba(15, 23, 42, .35);
      }
    }
  `]
})
export class AppLayoutComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  private readonly realtime = inject(RealtimeNotificationsService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly menuOpen = signal(false);
  readonly user = this.auth.currentUser;

  readonly links = computed(() => {
    const signedIn = this.auth.signedIn();
    const roles = this.user()?.roles ?? [];
    return LINKS.filter(l =>
      l.roles === 'everyone' ||
      (l.roles === 'guest' ? !signedIn : signedIn && (l.roles === 'all' || l.roles.some(r => roles.includes(r)))));
  });

  readonly roleLabel = computed(() =>
    (this.user()?.roles ?? [])
      .map(r => ROLE_LABELS[r as Role])
      .filter(Boolean)
      .join('، '));

  ngOnInit() {
    // Visitors browse the public pages; only a signed-in user has a profile and live notifications.
    if (this.auth.isAuthenticated) {
      if (!this.user()) this.auth.getCurrentUser().subscribe();
      const token = this.auth.accessToken;
      if (token) this.realtime.connect(token);
    }

    // Close the mobile menu after each navigation.
    this.router.events
      .pipe(filter(e => e instanceof NavigationEnd), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.menuOpen.set(false));
  }

  ngOnDestroy() { this.realtime.disconnect(); }

  logout() {
    this.realtime.disconnect();
    this.auth.logout();
  }

  @HostListener('document:keydown.escape')
  closeMenu() { this.menuOpen.set(false); }
}

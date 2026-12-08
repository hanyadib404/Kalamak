import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { centerAdminGuard } from './core/guards/center-admin.guard';

export const routes: Routes = [
  // The home page is the center's feed, open to visitors who are not signed in.
  { path: '', pathMatch: 'full', redirectTo: 'app/feed' },
  { path: 'login', loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent) },
  {
    // One layout (and navbar) for visitors and every role; each page below decides whether it needs a sign-in.
    path: '',
    loadComponent: () => import('./layout/app-layout.component').then(m => m.AppLayoutComponent),
    children: [
      { path: 'centers', loadComponent: () => import('./features/centers/centers.component').then(m => m.CentersComponent) },
      {
        path: 'center-admin',
        canActivate: [centerAdminGuard],
        loadComponent: () => import('./features/admin/center-admin.component').then(m => m.CenterAdminComponent)
      },
      {
        path: 'admin',
        canActivate: [authGuard],
        loadComponent: () => import('./features/admin/admin.component').then(m => m.AdminComponent)
      },
      {
        path: 'app',
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'feed' },
          { path: 'feed', loadComponent: () => import('./features/feed/feed.component').then(m => m.FeedComponent) },
          {
            path: '',
            canActivateChild: [authGuard],
            children: [
              { path: 'children', loadComponent: () => import('./features/children/children.component').then(m => m.ChildrenComponent) },
              { path: 'progress', loadComponent: () => import('./features/progress/progress.component').then(m => m.ProgressComponent) },
              { path: 'appointments', loadComponent: () => import('./features/appointments/appointments.component').then(m => m.AppointmentsComponent) },
              { path: 'security', loadComponent: () => import('./features/auth/change-password.component').then(m => m.ChangePasswordComponent) },
              { path: 'notifications', loadComponent: () => import('./features/notifications/notifications.component').then(m => m.NotificationsComponent) }
            ]
          }
        ]
      }
    ]
  },
  { path: '**', redirectTo: 'app/feed' }
];

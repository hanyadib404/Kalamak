import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const centerAdminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.isAuthenticated) return router.createUrlTree(['/app/feed']);

  return auth.getCurrentUser().pipe(
    map(user => user.roles.includes('CenterAdmin') ? true : router.createUrlTree(['/app'])),
    catchError(() => of(router.createUrlTree(['/app/feed'])))
  );
};

import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  // Visitors who are not signed in land on the public home page (the center's feed).
  return auth.isAuthenticated ? true : router.createUrlTree(['/app/feed']);
};

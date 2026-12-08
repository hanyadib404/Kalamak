import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const router = inject(Router);
  const auth = inject(AuthService);
  const token = localStorage.getItem('kalamak.accessToken');
  const authed = token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;

  return next(authed).pipe(
    catchError((error: unknown) => {
      // The session ended (expired or revoked token): forget it and go to the public home page (the feed).
      // A failed login is also a 401 but must stay on the login form.
      if (error instanceof HttpErrorResponse && error.status === 401 && token && !request.url.includes('/auth/login')) {
        auth.clearSession();
        void router.navigate(['/app/feed']);
      }
      return throwError(() => error);
    })
  );
};

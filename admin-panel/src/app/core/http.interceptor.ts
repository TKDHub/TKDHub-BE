import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ConnectionService } from './connection.service';

/** Adds the rest key and bearer token to calls to the Identity API, and renews the token once on a 401. */
export const identityInterceptor: HttpInterceptorFn = (req, next) => {
  const conn = inject(ConnectionService);
  const auth = inject(AuthService);

  if (!req.url.startsWith(conn.url)) return next(req);

  const withAuth = (token?: string) => req.clone({
    setHeaders: {
      'X-Rest-Key': conn.restKey,
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
  });

  // Register carries the token too, so Root can create Root users; only login / refresh go without it.
  const isAuthCall = /\/api\/Authentication\/(login|refresh-token)/.test(req.url);
  return next(withAuth(isAuthCall ? undefined : auth.session()?.accessToken)).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status !== 401 || isAuthCall || !auth.session()) return throwError(() => err);
      return from(auth.refresh()).pipe(
        switchMap(ok => {
          if (!ok) { void auth.logout(false); return throwError(() => err); }
          return next(withAuth(auth.session()?.accessToken));
        }),
      );
    }),
  );
};

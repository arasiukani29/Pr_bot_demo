import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { tap } from 'rxjs';

interface SignedInUser {
  token: string;
  employeeId: string;
  department: string;
  role: string;
}

@Injectable({ providedIn: 'root' })
export class AuthSession {
  private readonly http = inject(HttpClient);
  user?: SignedInUser;

  login(username: string, password: string) {
    return this.http.post<SignedInUser>('/api/auth/login', { username, password })
      .pipe(tap(user => { this.user = user; }));
  }
}

export const apiBearerInterceptor: HttpInterceptorFn = (request, next) => {
  const url = new URL(request.url, window.location.href);
  if (url.origin !== window.location.origin || !/^\/api(?:\/|$)/.test(url.pathname)) {
    return next(request);
  }
  const token = inject(AuthSession).user?.token;
  return next(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request);
};

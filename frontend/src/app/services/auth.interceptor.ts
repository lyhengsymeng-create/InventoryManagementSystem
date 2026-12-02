
import {
  HttpInterceptorFn,
  HttpErrorResponse,
} from '@angular/common/http';

import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

import { TokenStorageService } from './token-storage.service';
import { environment } from '../../environments/environment';

function isBackendRequest(requestUrl: string): boolean {
  try {
    const apiUrl = new URL(environment.apiBaseUrl);
    const targetUrl = new URL(requestUrl, apiUrl);

    return (
      targetUrl.origin === apiUrl.origin &&
      targetUrl.pathname.startsWith(
        `${apiUrl.pathname.replace(/\/+$/, '')}/`
      )
    );
  } catch {
    return false;
  }
}

function isPublicAuthRequest(requestUrl: string): boolean {
  try {
    const url = new URL(requestUrl, environment.apiBaseUrl);

    return (
      url.pathname === '/api/auth/login' ||
      url.pathname === '/api/auth/register'
    );
  } catch {
    return false;
  }
}

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const tokenStorage = inject(TokenStorageService);
  const router = inject(Router);

  const isBackend = isBackendRequest(request.url);
  const isPublicAuth = isPublicAuthRequest(request.url);

  const token = isBackend && !isPublicAuth
    ? tokenStorage.getToken()
    : null;

  const authenticatedRequest = token
    ? request.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`,
        },
      })
    : request;

  return next(authenticatedRequest).pipe(
    catchError((error: HttpErrorResponse) => {
      if (
        error.status === 401 &&
        isBackend &&
        !isPublicAuth
      ) {
        tokenStorage.clearToken();

        void router.navigate(['/login'], {
          queryParams: {
            returnUrl: router.url,
          },
        });
      }

      return throwError(() => error);
    })
  );
};

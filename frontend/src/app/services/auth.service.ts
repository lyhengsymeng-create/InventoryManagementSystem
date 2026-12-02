
import {
  Injectable,
  computed,
  inject,
  signal,
} from '@angular/core';

import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

import {
  LoginRequest,
  LoginResponse,
  UserResponse,
} from '../models/auth.model';

import { environment } from '../../environments/environment';
import { TokenStorageService } from './token-storage.service';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly tokenStorage = inject(TokenStorageService);

  private readonly apiUrl =
    `${environment.apiBaseUrl.replace(/\/+$/, '')}/api/auth`;

  readonly currentUser = signal<UserResponse | null>(
    this.tokenStorage.hasToken()
      ? this.tokenStorage.getUser()
      : null
  );

  readonly isLoggedIn = computed(
    () => this.tokenStorage.hasToken() && this.currentUser() !== null
  );

  readonly canDeleteProducts = computed(() => {
    const role = this.currentUser()?.role.trim().toUpperCase();

    return role === 'ADMIN' || role === 'MANAGER';
  });

  login(credentials: LoginRequest): Observable<LoginResponse> {
    const normalizedCredentials: LoginRequest = {
      email: credentials.email.trim(),
      password: credentials.password,
    };

    return this.http
      .post<LoginResponse>(
        `${this.apiUrl}/login`,
        normalizedCredentials
      )
      .pipe(
        tap((response) => {
          if (!this.isValidLoginResponse(response)) {
            throw new Error('Invalid login response from server.');
          }

          if (!response.user.isActive) {
            throw new Error('This user account is inactive.');
          }

          this.tokenStorage.saveToken(
            response.accessToken,
            response.expiresAtUtc
          );

          this.tokenStorage.saveUser(response.user);

          this.currentUser.set(response.user);
        })
      );
  }

  logout(): void {
    this.tokenStorage.clearToken();
    this.currentUser.set(null);
  }

  isAuthenticated(): boolean {
    const authenticated = this.tokenStorage.hasToken();

    if (!authenticated) {
      this.currentUser.set(null);
      return false;
    }

    return this.currentUser() !== null;
  }

  private isValidLoginResponse(
    response: LoginResponse | null
  ): response is LoginResponse {
    if (!response || typeof response !== 'object') {
      return false;
    }

    const user = response.user;

    return (
      typeof response.accessToken === 'string' &&
      response.accessToken.trim().length > 0 &&
      typeof response.expiresAtUtc === 'string' &&
      Number.isFinite(Date.parse(response.expiresAtUtc)) &&
      typeof response.tokenType === 'string' &&
      !!user &&
      typeof user.id === 'number' &&
      typeof user.fullName === 'string' &&
      typeof user.email === 'string' &&
      typeof user.role === 'string' &&
      typeof user.isActive === 'boolean' &&
      typeof user.createdAtUtc === 'string'
    );
  }
}

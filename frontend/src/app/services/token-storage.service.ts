
import {
  Injectable,
  PLATFORM_ID,
  inject,
} from '@angular/core';

import { isPlatformBrowser } from '@angular/common';
import { UserResponse } from '../models/auth.model';

@Injectable({
  providedIn: 'root',
})
export class TokenStorageService {
  private readonly platformId = inject(PLATFORM_ID);

  private readonly tokenKey = 'inventory_access_token';
  private readonly expirationKey = 'inventory_token_expiration';
  private readonly userKey = 'inventory_current_user';

  private get isBrowser(): boolean {
    return isPlatformBrowser(this.platformId);
  }

  saveToken(token: string, expiresAtUtc: string): void {
    if (!this.isBrowser) {
      return;
    }

    const expirationTime = Date.parse(expiresAtUtc);

    if (
      typeof token !== 'string' ||
      !token.trim() ||
      !Number.isFinite(expirationTime) ||
      expirationTime <= Date.now()
    ) {
      throw new Error('Invalid or expired authentication token.');
    }

    sessionStorage.setItem(this.tokenKey, token);
    sessionStorage.setItem(this.expirationKey, expiresAtUtc);
  }

  saveUser(user: UserResponse): void {
    if (!this.isBrowser) {
      return;
    }

    sessionStorage.setItem(this.userKey, JSON.stringify(user));
  }

  getUser(): UserResponse | null {
    if (!this.isBrowser) {
      return null;
    }

    const rawUser = sessionStorage.getItem(this.userKey);

    if (!rawUser) {
      return null;
    }

    try {
      const user: unknown = JSON.parse(rawUser);

      if (!this.isValidUser(user)) {
        this.clearToken();
        return null;
      }

      return user;
    } catch {
      this.clearToken();
      return null;
    }
  }

  getToken(): string | null {
    if (!this.isBrowser) {
      return null;
    }

    const token = sessionStorage.getItem(this.tokenKey);

    if (!token || this.isTokenExpired()) {
      this.clearToken();
      return null;
    }

    return token;
  }

  isTokenExpired(): boolean {
    if (!this.isBrowser) {
      return true;
    }

    const expiration = sessionStorage.getItem(this.expirationKey);

    if (!expiration) {
      return true;
    }

    const expirationTime = Date.parse(expiration);

    return (
      !Number.isFinite(expirationTime) ||
      expirationTime <= Date.now()
    );
  }

  hasToken(): boolean {
    return this.getToken() !== null;
  }

  clearToken(): void {
    if (!this.isBrowser) {
      return;
    }

    sessionStorage.removeItem(this.tokenKey);
    sessionStorage.removeItem(this.expirationKey);
    sessionStorage.removeItem(this.userKey);
  }

  private isValidUser(value: unknown): value is UserResponse {
    if (typeof value !== 'object' || value === null) {
      return false;
    }

    const user = value as Record<string, unknown>;

    return (
      typeof user['id'] === 'number' &&
      typeof user['fullName'] === 'string' &&
      typeof user['email'] === 'string' &&
      typeof user['role'] === 'string' &&
      typeof user['isActive'] === 'boolean' &&
      typeof user['createdAtUtc'] === 'string'
    );
  }
}

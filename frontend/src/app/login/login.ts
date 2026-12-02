
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../services/auth.service';
import { LoginRequest } from '../models/auth.model';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  isLoading = false;
  showPassword = false;
  errorMessage = '';

  readonly loginForm = this.fb.nonNullable.group({
    email: [
      '',
      [
        Validators.required,
        Validators.email,
        Validators.maxLength(256),
      ],
    ],
    password: [
      '',
      [
        Validators.required,
        Validators.maxLength(100),
      ],
    ],
  });

  get email() {
    return this.loginForm.controls.email;
  }

  get password() {
    return this.loginForm.controls.password;
  }

  togglePasswordVisibility(): void {
    this.showPassword = !this.showPassword;
  }

  submitLogin(): void {
    if (this.isLoading) {
      return;
    }

    this.errorMessage = '';

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    const credentials: LoginRequest = {
      email: this.email.value.trim(),
      password: this.password.value,
    };

    this.isLoading = true;

    this.authService
      .login(credentials)
      .pipe(
        finalize(() => {
          this.isLoading = false;
        })
      )
      .subscribe({
        next: () => {
          void this.router.navigateByUrl(
            this.getSafeReturnUrl()
          );
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.getLoginErrorMessage(error);
        },
      });
  }

  private getSafeReturnUrl(): string {
    const candidate =
      this.route.snapshot.queryParamMap.get('returnUrl');

    if (
      !candidate ||
      !candidate.startsWith('/') ||
      candidate.startsWith('//') ||
      candidate.includes('\\')
    ) {
      return '/products';
    }

    try {
      const parsedUrl = new URL(
        candidate,
        'https://inventory.local'
      );

      if (
        parsedUrl.origin !== 'https://inventory.local' ||
        parsedUrl.pathname === '/login' ||
        parsedUrl.pathname.startsWith('/login/')
      ) {
        return '/products';
      }

      return candidate;
    } catch {
      return '/products';
    }
  }

  private getLoginErrorMessage(
    error: HttpErrorResponse
  ): string {
    if (error.status === 0) {
      return 'Unable to connect to the server. Please check your connection and try again.';
    }

    if (error.status === 400) {
      return 'Please check your email and password format.';
    }

    if (error.status === 401) {
      return 'Invalid email or password. Please try again.';
    }

    if (error.status === 403) {
      return 'Your account does not have permission to sign in.';
    }

    if (error.status >= 500) {
      return 'The server is temporarily unavailable. Please try again later.';
    }

    return 'Unable to sign in. Please try again.';
  }
}

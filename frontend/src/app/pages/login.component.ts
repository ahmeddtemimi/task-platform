import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiError } from '../models';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule],
  template: `
    <section class="card">
      <h1>{{ mode() === 'login' ? 'Log in' : 'Create account' }}</h1>

      @if (error()) {
        <p class="error">{{ error() }}</p>
      }

      <form (ngSubmit)="submit()">
        @if (mode() === 'register') {
          <label for="name">Name</label>
          <input id="name" name="name" [(ngModel)]="name" required autocomplete="name" />
        }

        <label for="email">Email</label>
        <input id="email" name="email" type="email" [(ngModel)]="email" required autocomplete="email" />

        <label for="password">Password</label>
        <input id="password" name="password" type="password" [(ngModel)]="password"
               required minlength="8" autocomplete="current-password" />

        <button class="primary submit" type="submit" [disabled]="busy()">
          {{ busy() ? 'Please wait…' : mode() === 'login' ? 'Log in' : 'Register' }}
        </button>
      </form>

      <p class="muted switch">
        @if (mode() === 'login') {
          No account yet?
          <a href="#" (click)="toggle($event)">Register</a>
          · Demo: demo&#64;demo.local / Demo123456!
        } @else {
          Already registered?
          <a href="#" (click)="toggle($event)">Log in</a>
        }
      </p>
    </section>
  `,
  styles: [`
    .card {
      max-width: 380px;
      margin: 40px auto;
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: var(--radius);
      padding: 24px;
    }
    h1 { margin-top: 0; font-size: 22px; }
    .submit { width: 100%; margin-top: 20px; padding: 10px; }
    .switch { margin-top: 16px; text-align: center; }
  `],
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly mode = signal<'login' | 'register'>('login');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected name = '';
  protected email = 'demo@demo.local';
  protected password = 'Demo123456!';

  toggle(event: Event): void {
    event.preventDefault();
    this.error.set(null);
    this.mode.update((m) => (m === 'login' ? 'register' : 'login'));
  }

  submit(): void {
    this.busy.set(true);
    this.error.set(null);
    const request$ =
      this.mode() === 'login'
        ? this.auth.login(this.email.trim(), this.password)
        : this.auth.register(this.name.trim(), this.email.trim(), this.password);

    request$.subscribe({
      next: () => void this.router.navigate(['/projects']),
      error: (err: HttpErrorResponse) => {
        this.busy.set(false);
        const body = err.error as ApiError | undefined;
        this.error.set(body?.message ?? 'Could not reach the API. Is the backend running?');
      },
    });
  }
}

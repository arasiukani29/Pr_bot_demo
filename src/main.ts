import "zone.js";
import { Component, inject } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { AuthSession, apiBearerInterceptor } from './app/services/auth-session';
import { LeaveDashboardComponent } from './app/components/leave-dashboard/leave-dashboard.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule, LeaveDashboardComponent],
  template: `
    @if (session.user) {
      <app-leave-dashboard />
    } @else {
      <form (ngSubmit)="login()">
        <label>Username <input name="username" [(ngModel)]="username" autocomplete="username" required></label>
        <label>Password <input name="password" [(ngModel)]="password" type="password" autocomplete="current-password" required></label>
        <button type="submit">Sign in</button>
        <span role="alert">{{ error }}</span>
      </form>
    }`
})
class AppComponent {
  readonly session = inject(AuthSession);
  username = '';
  password = '';
  error = '';

  login(): void {
    this.session.login(this.username, this.password).subscribe({
      next: () => { this.password = ''; },
      error: () => { this.error = 'Unable to sign in.'; }
    });
  }
}

bootstrapApplication(AppComponent, {
  providers: [provideHttpClient(withInterceptors([apiBearerInterceptor]))]
});

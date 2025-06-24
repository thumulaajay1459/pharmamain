import { Component } from '@angular/core';
import { NgIf } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClientModule } from '@angular/common/http';
import { ApiService } from '../../services/api.service';
import { Router } from '@angular/router';
import { decodeJwtToken } from '../../utils/jwt';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [NgIf, FormsModule, HttpClientModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent {
  username: string = '';
  password: string = '';
  error: string = '';
  loading: boolean = false;

  constructor(private api: ApiService, private router: Router) {
    // Remove auto-redirect on already logged in user
  }

  onSubmit() {
    if (!this.username || !this.password) {
      this.error = 'Username and password are required.';
      return;
    }
    this.loading = true;
    this.error = '';
    this.api.login(this.username, this.password).subscribe({
      next: (res: any) => {
        this.loading = false;
        // Store token and user info in localStorage
        if (res.token) {
          localStorage.setItem('authToken', res.token);
          const decodedToken = decodeJwtToken(res.token);
          localStorage.setItem('user', JSON.stringify({
            username: decodedToken.username || this.username,
            role: decodedToken.role || res.role
          }));
        }
        const user = JSON.parse(localStorage.getItem('user') || '{}');
        const role = (user.role || res.role)?.toLowerCase();
        if (role === 'admin') {
          this.router.navigate(['/admin-dashboard']);
        } else if (role === 'doctor') {
          this.router.navigate(['/doctor-dashboard']);
        } else if (role === 'supplier') {
          this.router.navigate(['/supplier-dashboard']);
        } else {
          this.error = 'Unknown user role.';
        }
      },
      error: (err) => {
        this.loading = false;
        this.error = err.error?.message || 'Login failed. Please try again.';
      }
    });
  }

  goToRegister() {
    this.router.navigate(['/register']);
  }
}

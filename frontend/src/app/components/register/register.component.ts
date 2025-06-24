import { Component } from '@angular/core';
import { NgIf } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { HttpClientModule } from '@angular/common/http';
import { ApiService } from '../../services/api.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [NgIf, FormsModule, HttpClientModule],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss'
})
export class RegisterComponent {
  username: string = '';
  password: string = '';
  confirmPassword: string = '';
  role: string = 'doctor';
  email: string = '';
  error: string = '';
  loading: boolean = false;
  success: boolean = false;

  constructor(private api: ApiService, private router: Router) {}

  onSubmit(form: NgForm) {
    if (!this.username || !this.password || !this.confirmPassword || !this.role || !this.email) {
      this.error = 'All fields are required.';
      return;
    }
    if (this.password !== this.confirmPassword) {
      this.error = 'Passwords do not match.';
      return;
    }
    this.loading = true;
    this.error = '';
    this.api.register({ username: this.username, password: this.password, role: this.role, email: this.email }).subscribe({
      next: (res) => {
        this.loading = false;
        this.success = true; // Show popup
        setTimeout(() => {
          this.success = false;
          this.router.navigate(['/login']);
        }, 2000);
      },
      error: (err) => {
        this.loading = false;
        this.error = err.error?.message || 'Registration failed. Please try again.';
      }
    });
  }

  goToLogin() {
    this.router.navigate(['/login']);
  }
}

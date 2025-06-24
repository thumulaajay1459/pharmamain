import { Component } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'app-register-supplier',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './register-supplier.component.html',
  styleUrls: ['./register-supplier.component.scss']
})
export class RegisterSupplierComponent {
  registerForm: FormGroup;
  loading = false;
  error = '';
  success = '';

  constructor(private fb: FormBuilder, private http: HttpClient, private router: Router) {
    this.registerForm = this.fb.group({
      username: ['', [Validators.required, Validators.minLength(6), Validators.pattern('.*\\d.*')]],
      password: ['', Validators.required],
      contactEmail: ['', [Validators.required, Validators.email, Validators.minLength(6)]] // removed digit requirement
    });
  }

  submit() {
    if (this.registerForm.invalid) return;
    this.loading = true;
    this.error = '';
    this.success = '';
    const token = localStorage.getItem('authToken');
    const payload = {
      username: this.registerForm.value.username,
      password: this.registerForm.value.password,
      contactEmail: this.registerForm.value.contactEmail
    };
    this.http.post('http://localhost:5052/api/admin/suppliers', payload, {
      headers: { 'Authorization': `Bearer ${token}` }
    }).subscribe({
      next: (res: any) => {
        this.success = res.message || 'Supplier registered successfully.';
        this.loading = false;
        this.registerForm.reset();
      },
      error: err => {
        this.error = err?.error?.message || 'Failed to register supplier.';
        this.loading = false;
      }
    });
  }

  goBack() {
    this.router.navigate(['/admin-dashboard/suppliers']);
  }
}

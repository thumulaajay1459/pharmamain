import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { isTokenExpired, decodeJwtToken } from '../../utils/jwt';

@Component({
  selector: 'app-doctor-request-medicine',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './doctor-request-medicine.component.html',
  styleUrl: './doctor-request-medicine.component.scss'
})
export class DoctorRequestMedicineComponent {
  requestForm: FormGroup;
  loading = false;
  error = '';
  success = '';
  drugs: any[] = [];

  constructor(private fb: FormBuilder, private api: ApiService) {
    this.requestForm = this.fb.group({
      medicineName: ['', Validators.required],
      quantity: [1, [Validators.required, Validators.min(1)]]
    });
    // Fetch all drugs for validation
    this.api.getAllDrugs().subscribe({
      next: (drugs: any[]) => { this.drugs = drugs; },
      error: () => { this.drugs = []; }
    });
  }

  submitRequest() {
    if (this.requestForm.invalid) return;
    this.loading = true;
    this.error = '';
    this.success = '';
    const { medicineName, quantity } = this.requestForm.value;
    // Check for valid auth token before making request
    const token = localStorage.getItem('authToken');
    if (!token || isTokenExpired(token)) {
      this.loading = false;
      this.error = 'You are not logged in or your session has expired. Please log in again.';
      return;
    }
    // Debug: print decoded token and role
    const decoded = decodeJwtToken(token);
    console.log('Decoded JWT token:', decoded);
    // Accept both 'role' and 'Role' (case-insensitive)
    // Also print the token and Authorization header for backend debugging
    console.log('JWT token:', token);
    const userRole = (decoded.role || (decoded as any).Role || '').toLowerCase();
    if (userRole !== 'doctor') {
      this.loading = false;
      this.error = 'You are not logged in as a doctor. Please log in with a doctor account.';
      return;
    }
    // Print the outgoing request for debugging
    console.log('Submitting medicine request with Authorization header:', `Bearer ${token}`);
    // Only send medicineName and quantity
    this.api.requestMedicine({ medicineName, quantity }).subscribe({
      next: (res) => {
        this.success = res.message || 'Request submitted.';
        this.loading = false;
        this.requestForm.reset({ quantity: 1 });
        // Redirect to main page after successful registration
        setTimeout(() => {
          window.location.href = '/doctor-dashboard';
        }, 500);
      },
      error: (err) => {
        // Log the full error for debugging
        console.error('Request error:', err);
        this.error = (err?.error?.message || err?.message || 'Failed to submit request.') + (err?.error ? ' (Details in console)' : '');
        this.loading = false;
      }
    });
  }
}

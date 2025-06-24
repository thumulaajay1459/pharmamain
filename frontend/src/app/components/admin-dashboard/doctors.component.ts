import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-doctors',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './doctors.component.html',
  styleUrls: ['./doctors.component.scss']
})
export class DoctorsComponent implements OnInit {
  doctors: any[] = [];
  loading = true;
  error = '';

  constructor(private http: HttpClient) {}

  ngOnInit() {
    const token = localStorage.getItem('authToken');
    this.http.get<any[]>('http://localhost:5052/api/doctors', {
      headers: { 'Authorization': `Bearer ${token}` }
    }).subscribe({
      next: (data: any) => {
        console.log('Doctors API response:', data);
        // Normalize keys to camelCase for template compatibility
        this.doctors = (data || []).map((doc: any) => ({
          id: doc.id ?? doc.Id,
          name: doc.name ?? doc.Name ?? doc.username ?? doc.Username ?? '',
          email: doc.email ?? doc.Email
        }));
        this.loading = false;
      },
      error: err => {
        console.error('Doctors API error:', err);
        // Log the raw error response for debugging
        if (err && err.error && typeof err.error === 'string') {
          console.error('Raw error response body:', err.error);
        }
        if (err instanceof ErrorEvent) {
          this.error = 'Client/network error: ' + err.message;
        } else {
          this.error = `Failed to load doctors. Status: ${err.status} - ${err.statusText}. Message: ${err?.error?.message || err.message || JSON.stringify(err)}`;
        }
        this.loading = false;
      }
    });
  }

  removeDoctor(id: number, index: number) {
    if (!confirm('Are you sure you want to remove this doctor?')) return;
    const token = localStorage.getItem('authToken');
    this.http.delete(`http://localhost:5052/api/doctors/${id}`, {
      headers: { 'Authorization': `Bearer ${token}` }
    }).subscribe({
      next: () => {
        this.doctors.splice(index, 1);
      },
      error: err => {
        alert('Failed to remove doctor: ' + (err?.error?.message || err.message || 'Unknown error'));
      }
    });
  }
}

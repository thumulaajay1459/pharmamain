import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-suppliers',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './suppliers.component.html',
  styleUrls: ['./suppliers.component.scss']
})
export class SuppliersComponent implements OnInit {
  suppliers: any[] = [];
  loading = true;
  error = '';

  constructor(private http: HttpClient) {}

  ngOnInit() {
    // Use the full backend URL for direct API call
    const token = localStorage.getItem('authToken');
    this.http.get<any[]>('http://localhost:5052/api/admin/suppliers', {
      headers: { 'Authorization': `Bearer ${token}` }
    }).subscribe({
      next: (data: any) => {
        console.log('Suppliers API response:', data);
        this.suppliers = data || [];
        this.loading = false;
      },
      error: err => {
        console.error('Suppliers API error:', err);
        if (err && err.error && typeof err.error === 'string') {
          console.error('Raw error response body:', err.error);
        }
        if (err instanceof ErrorEvent) {
          this.error = 'Client/network error: ' + err.message;
        } else {
          this.error = `Failed to load suppliers. Status: ${err.status} - ${err.statusText}. Message: ${err?.error?.message || err.message || JSON.stringify(err)}`;
        }
        this.loading = false;
      }
    });
  }

  removeSupplier(id: number, index: number) {
    if (!confirm('Are you sure you want to remove this supplier?')) return;
    const token = localStorage.getItem('authToken');
    this.http.delete(`http://localhost:5052/api/admin/suppliers/${id}`, {
      headers: { 'Authorization': `Bearer ${token}` }
    }).subscribe({
      next: () => {
        this.suppliers.splice(index, 1);
      },
      error: err => {
        alert('Failed to remove supplier: ' + (err?.error?.message || err.message || 'Unknown error'));
      }
    });
  }
}

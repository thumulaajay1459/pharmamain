import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  drugs: any[] = [];
  loading = true;
  error = '';

  constructor(private api: ApiService) {}

  ngOnInit() {
    const user = JSON.parse(localStorage.getItem('user') || '{}');
    if (user && user.role && user.role.toLowerCase() === 'doctor') {
      this.api.getAllDrugsForDoctor().subscribe({
        next: (drugs) => {
          this.drugs = drugs;
          this.loading = false;
        },
        error: (err) => {
          this.error = err?.error?.message || 'Failed to load drugs.';
          this.loading = false;
        }
      });
    } else {
      this.api.getAllAvailableDrugs().subscribe({
        next: (drugs) => {
          this.drugs = drugs;
          this.loading = false;
        },
        error: (err) => {
          this.error = err?.error?.message || 'Failed to load drugs.';
          this.loading = false;
        }
      });
    }
  }
}

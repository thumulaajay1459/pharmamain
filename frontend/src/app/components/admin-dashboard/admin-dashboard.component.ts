import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule], // Add CommonModule for ngIf, ngFor, pipes
  templateUrl: './admin-dashboard.component.html',
  styleUrl: './admin-dashboard.component.scss'
})
export class AdminDashboardComponent {
  expiredDrugs: any[] = [];
  loadingExpired = true;
  expiredError = '';

  showDrugs = false;
  allDrugs: any[] = [];
  loadingDrugs = true;
  drugsError = '';

  pendingApprovals: any[] = [];
  loadingApprovals = false;
  approvalsError = '';
  showApprovals = false;

  showDashboard = false;

  constructor(private router: Router, private api: ApiService) {
    this.loadExpiredDrugs();
    this.loadAllDrugs();
  }

  ngOnInit() {
    const token = localStorage.getItem('authToken');
    if (!token) {
      this.router.navigate(['/login']);
      return;
    }
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const role = (payload.role || payload.Role || '').toLowerCase();
      if (role !== 'admin') {
        this.router.navigate(['/login']);
        return;
      }
      this.showDashboard = true;
    } catch {
      this.router.navigate(['/login']);
    }
  }

  loadExpiredDrugs() {
    this.loadingExpired = true;
    this.expiredError = '';
    this.api.getExpiredDrugs().subscribe({
      next: drugs => {
        this.expiredDrugs = drugs;
        this.loadingExpired = false;
      },
      error: err => {
        this.expiredError = 'Failed to load expired drugs.';
        this.loadingExpired = false;
      }
    });
  }

  toggleDrugsList() {
    this.showDrugs = !this.showDrugs;
    if (this.showDrugs && this.allDrugs.length === 0) {
      this.loadAllDrugs();
    }
  }

  loadAllDrugs() {
    this.loadingDrugs = true;
    this.drugsError = '';
    this.api.getAllAvailableDrugs().subscribe({
      next: drugs => {
        this.allDrugs = drugs;
        this.loadingDrugs = false;
      },
      error: err => {
        this.drugsError = 'Failed to load available drugs.';
        this.loadingDrugs = false;
      }
    });
  }

  onShowApprovals() {
    this.showApprovals = true;
    this.loadPendingApprovals();
  }

  loadPendingApprovals() {
    this.loadingApprovals = true;
    this.approvalsError = '';
    this.api.getPendingApprovals().subscribe({
      next: (pending) => {
        this.pendingApprovals = pending;
        this.loadingApprovals = false;
      },
      error: (err) => {
        this.approvalsError = 'Failed to load pending approvals.';
        this.loadingApprovals = false;
      }
    });
  }

  approveUser(userId: number) {
    this.api.approveUser(userId).subscribe({
      next: () => {
        this.pendingApprovals = this.pendingApprovals.filter(u => (u.Id || u.id) !== userId);
      },
      error: (err) => {
        alert('Failed to approve user: ' + (err?.error?.message || err?.message));
      }
    });
  }

  // Add navigation methods for each box
  goToDoctors() {
    this.router.navigate(['/admin-dashboard/doctors']);
  }
  goToSuppliers() {
    this.router.navigate(['/admin-dashboard/suppliers']);
  }
  goToSales() {
    this.router.navigate(['/admin-dashboard/sales']);
  }
  goToRequests() {
    this.router.navigate(['/admin-dashboard/requests']);
  }
  goToRegisterDoctor() {
    this.router.navigate(['/admin-dashboard/register-doctor']);
  }
  goToRegisterSupplier() {
    this.router.navigate(['/admin-dashboard/register-supplier']);
  }
  goToDoctorOrdersSummary() {
    this.router.navigate(['/admin-dashboard/doctor-orders-summary']);
  }
}

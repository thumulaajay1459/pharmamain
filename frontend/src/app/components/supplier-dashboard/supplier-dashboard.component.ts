import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../services/api.service';
import { OrdersComponent } from './orders.component';

@Component({  selector: 'app-supplier-dashboard',
  standalone: true,
  imports: [CommonModule, OrdersComponent],
  templateUrl: './supplier-dashboard.component.html',
  styleUrl: './supplier-dashboard.component.scss'
})
export class SupplierDashboardComponent implements OnInit {
  buttonActive = false;
  totalOrders: number | null = null;
  showOrders = true; // Always show Orders section
  showDashboard = false;

  constructor(private router: Router, private api: ApiService) {}

  ngOnInit() {
    const token = localStorage.getItem('authToken');
    if (!token) {
      this.router.navigate(['/login']);
      return;
    }
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const role = (payload.role || payload.Role || '').toLowerCase();
      if (role !== 'supplier') {
        this.router.navigate(['/login']);
        return;
      }
      this.showDashboard = true;
    } catch {
      this.router.navigate(['/login']);
    }

    this.api.getTotalOrdersForSupplier().subscribe({
      next: (res) => this.totalOrders = res.totalOrders,
      error: () => this.totalOrders = null
    });
  }

  goToDrugManagement() {
    this.router.navigate(['/supplier-drugs']);
  }

  goToAnalytics() {
    this.router.navigate(['/supplier-analytics']);
  }

  goToDrugRequests() {
    this.router.navigate(['/supplier-drug-requests']);
  }
}

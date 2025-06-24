import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-admin-sales',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './admin-sales.component.html',
  styleUrl: './admin-sales.component.scss'
})
export class AdminSalesComponent implements OnInit {
  sales: any[] = [];
  totalActualPrice = 0;
  totalProfit = 0;
  loading = true;
  error = '';

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.api.getSalesReport().subscribe({
      next: (res: any) => {
        this.sales = res.sales || [];
        this.totalActualPrice = res.totalActualPrice || 0;
        this.totalProfit = res.totalProfit || 0;
        this.loading = false;
      },
      error: (err: any) => {
        this.error = err?.error?.message || 'Failed to load sales report.';
        this.loading = false;
      }
    });
  }
}

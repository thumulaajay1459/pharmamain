import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-supplier-analytics',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './analytics.component.html',
  styleUrl: './analytics.component.scss'
})
export class AnalyticsComponent implements OnInit {
  sales: Array<{ DrugName: string; QuantitySold: number; TotalSales: number }> = [];
  totalEarnings: number = 0;
  loading = true;
  error = '';

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.api.getSupplierSalesReport().subscribe({
      next: (res: any) => {
        this.sales = res.Sales;
        this.totalEarnings = res.TotalEarnings;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message || 'Failed to load analytics.';
        this.loading = false;
      }
    });
  }
}

import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-sales',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './sales.component.html',
  styleUrls: ['./sales.component.scss']
})
export class SalesComponent implements OnInit {
  totalSales: number = 0;
  profit: number = 0;
  salesList: any[] = [];
  loading = true;
  error = '';

  constructor(private http: HttpClient) {}

  ngOnInit() {
    this.http.get<any>('http://localhost:5052/api/reports/sales').subscribe({
      next: (data: any) => {
        this.totalSales = data.TotalRevenue || 0;
        this.profit = data.Profit || 0;
        this.salesList = data.Sales || [];
        this.loading = false;
      },
      error: err => {
        this.error = 'Failed to load sales data.';
        this.loading = false;
      }
    });
  }
}

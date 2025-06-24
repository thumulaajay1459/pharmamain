import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-supplier-orders',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './orders.component.html',
  styleUrl: './orders.component.scss'
})
export class OrdersComponent implements OnInit {
  orderDetails: Array<{
    DrugName: string;
    DoctorName: string;
    Quantity: number;
    CostPrice: number;
    OrderDate: string;
  }> = [];
  loading = true;
  error = '';

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.api.getSupplierSoldDrugs().subscribe({
      next: (res) => {
        // Defensive: ensure array and fields exist
        this.orderDetails = Array.isArray(res) ? res.map(order => ({
          DrugName: order.DrugName || order.drugName || '',
          DoctorName: order.DoctorName || order.doctorName || '',
          Quantity: order.Quantity || order.quantity || 0,
          CostPrice: order.CostPrice || order.costPrice || order.Cost || order.cost || 0,
          OrderDate: order.OrderDate || order.orderDate || ''
        })) : [];
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message || 'Failed to load sold drugs.';
        this.loading = false;
      }
    });
  }
}

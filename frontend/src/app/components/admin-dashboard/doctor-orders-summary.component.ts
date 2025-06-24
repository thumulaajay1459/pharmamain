import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-doctor-orders-summary',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './doctor-orders-summary.component.html',
  styleUrl: './doctor-orders-summary.component.scss'
})
export class DoctorOrdersSummaryComponent implements OnInit {
  loading = true;
  error = '';
  summary: any[] = [];
  selectedDoctor: any = null;

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.loading = true;
    this.api.getDoctorOrdersSummary().subscribe({
      next: (data) => {
        // Defensive mapping for backend property names
        this.summary = (data || []).map(order => ({
          drugName: order.DrugName || order.drugName || '',
          supplierName: order.SupplierName || order.supplierName || '',
          doctorName: order.DoctorName || order.doctorName || '',
          quantity: order.Quantity || order.quantity || 0,
          price: order.Price || order.price || 0,
          date: order.Date || order.date || '',
          totalPrice: order.TotalPrice || order.totalPrice || order.Price || order.price || 0
        }));
        this.loading = false;
      },
      error: (err) => {
        this.error = 'Failed to load doctor orders summary.';
        this.loading = false;
      }
    });
  }

  showDetails(doctor: any) {
    this.selectedDoctor = doctor;
  }

  closeDetails() {
    this.selectedDoctor = null;
  }

  get grandTotalPrice(): number {
    return this.summary.reduce((sum, o) => sum + (o.totalPrice || 0), 0);
  }
}
